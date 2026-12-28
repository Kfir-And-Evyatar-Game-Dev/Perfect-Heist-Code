using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

/// <summary>Shares plans and coordinates each attempt in a two-player heist room.</summary>
public sealed class HeistCoop : MonoBehaviour
{
    const int Plan = 1, StartRun = 2, Result = 3, Reject = 4, RequestPlan = 5;
    const int Channel = 0x4D555332;
    const int MaxPacketBytes = 32768;
    /// <summary>From "both ready" to the run: time for the start message to reach the other player.</summary>
    const float StartDelaySeconds = 1.5f;

    const string UnnamedPartner = "Player 2";
    const int MaxNameLength = 14;   // longer names are cut to fit their card

    /// <summary>What a player is doing now, as the status bar shows it.</summary>
    public enum PlayerState { Planning, Ready, InHeist, Offline }

    [Serializable]
    sealed class Packet
    {
        public int type, round, sequence, tick;
        public bool ready, success, alarm;
        public float time;
        public string reason, name;
        public OnlineCrewPlan[] crew;
    }

    NetworkRunner runner;
    NetworkDelegates callbacks;
    PlayerRef partner;
    PlanningUI ui;
    Packet pendingPlan, nextRoundPlan, scheduled, outcome;
    bool host, localReady, remoteReady, running, failedConnection;
    int round, sendSequence, remoteSequence, hostCrew;
    CharacterRole[] crewRoles;
    string partnerName;

    public bool Connected => runner != null && runner.IsRunning && runner.ActivePlayers.Contains(partner);
    public bool Owns(Character character) => character != null && Owns(character.Role, host);
    /// <summary>Until the start is set, a player can say "ready" and also take it back.</summary>
    public bool CanToggleReady => Connected && scheduled == null && !running;
    public bool CanEdit(Character character) => CanToggleReady && !localReady && character != null && Owns(character.Role, host);
    public string ButtonText => !Connected ? "OFFLINE" : !CanToggleReady ? "WAITING" : localReady ? "CANCEL" : "READY";
    public string Status => !Connected ? "Partner disconnected. Return home to start another room."
        : scheduled != null ? "Both ready. Starting the heist..."
        : localReady ? $"Waiting for {PartnerName}. Press CANCEL to change your plan."
        : "Plan your robbers' moves, then press READY.";

    /// <summary>The characters this player plans.</summary>
    public IEnumerable<CharacterRole> MyRoles => crewRoles.Where(role => Owns(role, host));
    /// <summary>The partner's account name, or "Player 2" when the partner isn't signed in.</summary>
    public string PartnerName => string.IsNullOrWhiteSpace(partnerName) ? UnnamedPartner : partnerName;
    public PlayerState MyState => StateOf(localReady);
    public PlayerState PartnerState => Connected ? StateOf(remoteReady) : PlayerState.Offline;

    PlayerState StateOf(bool ready) => running ? PlayerState.InHeist
        : ready || scheduled != null ? PlayerState.Ready : PlayerState.Planning;

    public void Configure(NetworkRunner connection, int assignedHostCrew, CharacterRole[] selectedCrew)
    {
        runner = connection;
        hostCrew = assignedHostCrew;
        crewRoles = selectedCrew;
        host = runner.IsSharedModeMasterClient;
        partner = runner.ActivePlayers.Single(player => player != runner.LocalPlayer);
        callbacks = new NetworkDelegates();
        callbacks.OnReliableDataReceived += Receive;
        runner.AddCallbacks(callbacks);
    }

    public void Bind(PlanningUI planning)
    {
        ui = planning;
        ui.Clock.OnRunEnded += OnRunEnded;
        if (pendingPlan != null)
        {
            ApplyPartner(pendingPlan);
            pendingPlan = null;
        }
        PublishPlan();
        Send(new Packet { type = RequestPlan });
        ui.SetStatus(Status);
    }

    bool Owns(CharacterRole role, bool isHost)
    {
        int bit = OnlineCrewSelection.RoleBit(role);
        return bit != 0 && ((hostCrew & bit) != 0) == isHost;
    }

    OnlineCrewPlan[] Capture(bool all = false) => ui.Spawner.Characters
        .Where(character => all || Owns(character.Role, host))
        .Select(character => OnlineCrewPlan.Capture(character, ui.Spawner.World)).ToArray();

    public void PublishPlan()
    {
        if (ui == null || !Connected || running || scheduled != null) return;
        Send(new Packet { type = Plan, ready = localReady, name = CloudProgress.Username, crew = Capture() });
    }

    public void ToggleReady()
    {
        if (!CanToggleReady || ui.Clock.State != RunState.Planning) return;
        localReady = !localReady;
        PublishPlan();
        ui.SetStatus(Status);
        TrySchedule();
    }

    void Send(Packet packet)
    {
        if (!Connected) return;
        packet.sequence = ++sendSequence;
        packet.round = round;
        var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(packet));
        runner.SendReliableDataToPlayer(partner, ReliableKey.FromInts(Channel, packet.sequence, runner.LocalPlayer.RawEncoded, 0), bytes);
    }

    void Receive(NetworkRunner source, PlayerRef sender, ReliableKey key, ReadOnlySpan<byte> bytes)
    {
        if (source != runner || bytes.Length == 0 || bytes.Length > MaxPacketBytes) return;
        Packet packet;
        try { packet = JsonUtility.FromJson<Packet>(Encoding.UTF8.GetString(bytes.ToArray())); }
        catch (ArgumentException) { return; }
        // The cloud relay can report its own connection as the transport sender.
        // A room has one partner; use the application key to identify its message.
        if (packet == null || !key.Equals(ReliableKey.FromInts(Channel, packet.sequence, partner.RawEncoded, 0))) return;
        if (packet.round == round + 1 && packet.type == Plan && running)
        {
            if (nextRoundPlan == null || nextRoundPlan.sequence < packet.sequence) nextRoundPlan = packet;
            return;
        }
        if (packet.round != round) return;

        switch (packet.type)
        {
            case RequestPlan:
                PublishPlan();
                break;
            case Plan when packet.sequence > remoteSequence:
                remoteSequence = packet.sequence;
                if (ui == null) pendingPlan = packet;
                else if (!running && scheduled == null) ApplyPartner(packet);
                break;
            // Also after this player pressed "cancel": the host set the start before the cancel reached it,
            // so the run goes on with the plans that were ready, the same on both sides.
            case StartRun when !host && !running && scheduled == null:
                if (Apply(packet.crew, null))
                {
                    scheduled = packet;
                    ui.SetStatus(Status);
                }
                break;
            case Result when !host && outcome == null && (running || scheduled != null || localReady):
                outcome = packet;
                break;
            case Reject when !host && !running && scheduled == null:
                ClearReadiness();
                ui.SetStatus(packet.reason);
                break;
        }
    }

    void ApplyPartner(Packet packet)
    {
        if (!Apply(packet.crew, !host)) return;
        remoteReady = packet.ready;
        partnerName = packet.name?.Trim();
        if (partnerName?.Length > MaxNameLength) partnerName = partnerName.Substring(0, MaxNameLength) + "...";
        Debug.Log($"Heist co-op received {packet.crew.Sum(plan => plan.actions.Length)} partner actions (ready: {remoteReady}).");
        ui.SetStatus(Status);
        TrySchedule();
    }

    bool Apply(OnlineCrewPlan[] crew, bool? owner)
    {
        if (ui == null || crew == null) return false;
        var replacements = new Dictionary<Character, List<Command>>();
        foreach (OnlineCrewPlan plan in crew)
        {
            if (plan == null) return false;
            var role = (CharacterRole)plan.role;
            if (owner.HasValue && !Owns(role, owner.Value)) return false;
            Character character = ui.Spawner.Characters.Find(item => item.Role == role);
            if (character == null || replacements.ContainsKey(character) ||
                !plan.TryDecode(ui.Spawner.World, out var actions)) return false;
            replacements.Add(character, actions);
        }
        int expected = ui.Spawner.Characters.Count(character => !owner.HasValue || Owns(character.Role, owner.Value));
        if (replacements.Count != expected) return false;
        foreach (var replacement in replacements)
        {
            replacement.Key.Plan.Clear();
            replacement.Key.Plan.AddRange(replacement.Value);
        }
        ui.PlanChanged();
        return true;
    }

    void TrySchedule()
    {
        if (!host || !localReady || !remoteReady || scheduled != null || running ||
            ui.Clock.State != RunState.Planning) return;

        if (!ui.CanRunOnline())
        {
            const string reason = "Fix the red steps before running the heist.";
            ClearReadiness();
            Send(new Packet { type = Reject, reason = reason });
            ui.SetStatus(reason);
            return;
        }

        // Both peers start from the same immutable plan on a future Fusion tick.
        scheduled = new Packet
        {
            type = StartRun,
            crew = Capture(true),
            tick = runner.Tick.Raw + Mathf.CeilToInt(StartDelaySeconds / runner.DeltaTime)
        };
        Send(scheduled);
        ui.SetStatus(Status);
    }

    void Update()
    {
        if (ui == null) return;
        if (!Connected)
        {
            if (!failedConnection)
            {
                ui.SetStatus(Status);
                if (running || scheduled != null)
                {
                    ui.Clock.CompleteOnlineRun(ui.Clock.RunTime, ui.Clock.AlarmRaised);
                    ui.ShowOnlineResult(false, "Partner disconnected.");
                }
            }
            failedConnection = true;
            return;
        }
        if (scheduled != null && runner.Tick.Raw >= scheduled.tick)
        {
            scheduled = null;
            running = true;
            ui.StartOnlineRun();
        }
        if (!host && running && outcome != null)
        {
            Packet result = outcome;
            ui.Clock.CompleteOnlineRun(result.time, result.alarm);
            FinishRound();
            Debug.Log("Heist co-op result: " + result.reason);
            ui.ShowOnlineResult(result.success, result.reason);
        }
    }

    void OnRunEnded(bool success, string reason)
    {
        if (!running || !host) return;
        Send(new Packet
        {
            type = Result,
            success = success,
            reason = reason,
            time = ui.Clock.RunTime,
            alarm = ui.Clock.AlarmRaised
        });
        FinishRound();
        Debug.Log("Heist co-op result: " + reason);
        ui.ShowOnlineResult(success, reason);
    }

    void FinishRound()
    {
        round++;
        running = false;
        outcome = null;
        ClearReadiness();
        if (nextRoundPlan != null)
        {
            remoteSequence = nextRoundPlan.sequence;
            ApplyPartner(nextRoundPlan);
            nextRoundPlan = null;
        }
    }

    void ClearReadiness() => localReady = remoteReady = false;

    void OnDestroy()
    {
        if (ui != null) ui.Clock.OnRunEnded -= OnRunEnded;
        if (runner != null && callbacks != null) runner.RemoveCallbacks(callbacks);
    }
}
