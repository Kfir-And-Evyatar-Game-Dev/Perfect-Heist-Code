using System;
using System.Linq;
using System.Text;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

/// <summary>The room host settles crew choices and starts the heist after both players confirm.</summary>
public sealed class OnlineCrewSelection : MonoBehaviour
{
    const int Sync = 1, Toggle = 2, Confirm = 3, State = 4;
    const int Channel = 0x48454953;
    const int MaxMessageBytes = 512;
    const float SyncEverySeconds = 1f;   // the guest asks again until the host's heist arrives

    [Serializable]
    sealed class Message
    {
        public int type, sequence, revision, role, hostCrew, guestCrew;
        public bool hostReady, guestReady, enter;
        public string scene;
    }

    NetworkRunner runner;
    NetworkDelegates callbacks;
    PlayerRef partner;
    LevelInfo level;
    Action<LevelInfo> showSelection;
    Action<LevelInfo, int, int> enterHeist;
    bool host, hostReady, guestReady, finished, waitingForHost, disconnected;
    float nextSync;
    int hostCrew, guestCrew, revision, outgoing, incoming;

    public event Action Changed;
    public bool Connected => runner != null && runner.IsRunning && runner.ActivePlayers.Contains(partner);
    public int CrewCount => CharacterCatalog.All.Count(info => Assigned(info.role));
    bool Complete => level != null && CrewCount == level.teamSize && HasFairShare(hostCrew) && HasFairShare(guestCrew);
    public bool MyReady => host ? hostReady : guestReady;
    public bool CanConfirm => Connected && !waitingForHost && Complete && !finished;
    public string Status => !Connected ? "Partner disconnected. Go back to open a new room." :
        $"You: {(MyReady ? "ready" : "choosing")}  |  Partner: {((host ? guestReady : hostReady) ? "ready" : "choosing")}";

    public static int RoleBit(CharacterRole role) => 1 << (int)role;

    public bool Assigned(CharacterRole role) => ((hostCrew | guestCrew) & RoleBit(role)) != 0;
    public bool Yours(CharacterRole role) => ((host ? hostCrew : guestCrew) & RoleBit(role)) != 0;

    public bool CanChoose(CharacterRole role) => Connected && !waitingForHost && !finished && CanChange(role, host);

    bool CanChange(CharacterRole role, bool forHost)
    {
        if (level == null || CharacterCatalog.Get(role) == null || !level.Allows(role) ||
            (forHost ? hostReady : guestReady)) return false;
        int own = forHost ? hostCrew : guestCrew;
        int other = forHost ? guestCrew : hostCrew;
        int bit = RoleBit(role);
        if ((other & bit) != 0) return false;
        return (own & bit) != 0 || (CrewCount < level.teamSize && CountOf(own) < CrewShare.MaxPerPlayer(level.teamSize));
    }

    static int CountOf(int crew) => CharacterCatalog.All.Count(info => (crew & RoleBit(info.role)) != 0);

    bool HasFairShare(int crew) => crew != 0 && CountOf(crew) <= CrewShare.MaxPerPlayer(level.teamSize);

    public void Configure(NetworkRunner connection, LevelInfo hostLevel, Action<LevelInfo> show,
        Action<LevelInfo, int, int> enter)
    {
        runner = connection;
        partner = runner.ActivePlayers.Single(player => player != runner.LocalPlayer);
        host = runner.IsSharedModeMasterClient;
        level = hostLevel;
        showSelection = show;
        enterHeist = enter;
        callbacks = new NetworkDelegates();
        callbacks.OnReliableDataReceived += Receive;
        runner.AddCallbacks(callbacks);
    }

    void Update()
    {
        if (finished || runner == null) return;
        bool lost = !Connected;
        if (disconnected != lost)
        {
            disconnected = lost;
            Changed?.Invoke();
        }
        if (!lost && !host && level == null && Time.unscaledTime >= nextSync)
        {
            nextSync = Time.unscaledTime + SyncEverySeconds;
            Send(new Message { type = Sync });
        }
    }

    public void Choose(CharacterRole role)
    {
        if (!CanChoose(role)) return;
        if (host)
        {
            ChangeCrew(role, true);
            Publish();
        }
        else Request(new Message { type = Toggle, revision = revision, role = (int)role });
    }

    public void ConfirmCrew()
    {
        if (!CanConfirm) return;
        if (host)
        {
            hostReady = !hostReady;
            Publish();
        }
        else Request(new Message { type = Confirm, revision = revision });
    }

    void Request(Message message)
    {
        waitingForHost = true;
        Send(message);
        Changed?.Invoke();
    }

    void ChangeCrew(CharacterRole role, bool forHost)
    {
        if (!CanChange(role, forHost)) return;
        int bit = RoleBit(role);
        if (forHost) hostCrew ^= bit;
        else guestCrew ^= bit;
        revision++;
        hostReady = guestReady = false;
    }

    void Send(Message message)
    {
        if (!Connected) return;
        message.sequence = ++outgoing;
        byte[] data = Encoding.UTF8.GetBytes(JsonUtility.ToJson(message));
        runner.SendReliableDataToPlayer(partner, ReliableKey.FromInts(Channel, message.sequence, runner.LocalPlayer.RawEncoded, 0), data);
    }

    void Receive(NetworkRunner source, PlayerRef sender, ReliableKey key, ReadOnlySpan<byte> data)
    {
        if (finished || source != runner || data.Length == 0 || data.Length > MaxMessageBytes) return;
        Message message;
        try { message = JsonUtility.FromJson<Message>(Encoding.UTF8.GetString(data.ToArray())); }
        catch (ArgumentException) { return; }

        // Shared Mode identifies the relay in the callback. Use the application key
        // to distinguish this protocol and the other player, just as in HeistCoop.
        if (message == null || message.sequence <= incoming ||
            !key.Equals(ReliableKey.FromInts(Channel, message.sequence, partner.RawEncoded, 0))) return;
        incoming = message.sequence;
        if (host)
        {
            if (message.revision == revision)
            {
                if (message.type == Toggle) ChangeCrew((CharacterRole)message.role, false);
                if (message.type == Confirm && Complete) guestReady = !guestReady;
            }
            Publish();
            return;
        }

        LevelInfo chosen = LevelInfo.All.FirstOrDefault(candidate => !candidate.isTutorial && candidate.sceneName == message.scene);
        if (message.type != State || chosen == null || (level != null && level != chosen)) return;
        int allowed = CharacterCatalog.All.Where(info => chosen.Allows(info.role)).Aggregate(0, (mask, info) => mask | RoleBit(info.role));
        if (((message.hostCrew | message.guestCrew) & ~allowed) != 0 ||
            (message.hostCrew & message.guestCrew) != 0) return;

        bool first = level == null;
        level = chosen;
        waitingForHost = false;
        revision = message.revision;
        hostCrew = message.hostCrew;
        guestCrew = message.guestCrew;
        hostReady = message.hostReady;
        guestReady = message.guestReady;
        if (first) showSelection(level);
        if (message.enter && Complete && hostReady && guestReady) Enter();
        else Changed?.Invoke();
    }

    void Publish()
    {
        bool enter = Complete && hostReady && guestReady;
        Send(new Message
        {
            type = State,
            scene = level.sceneName,
            revision = revision,
            hostCrew = hostCrew,
            guestCrew = guestCrew,
            hostReady = hostReady,
            guestReady = guestReady,
            enter = enter
        });
        if (enter) Enter();
        else Changed?.Invoke();
    }

    void Enter()
    {
        finished = true;
        runner.RemoveCallbacks(callbacks);
        callbacks = null;
        Debug.Log($"Heist crew confirmed: {level.sceneName}, host={hostCrew}, guest={guestCrew}.");
        enterHeist(level, hostCrew, guestCrew);
        Destroy(this);
    }

    void OnDestroy()
    {
        if (runner != null && callbacks != null) runner.RemoveCallbacks(callbacks);
    }
}
