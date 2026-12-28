using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum RunState { Planning, Running, Ended }

/// <summary>
/// The run clock: switches between planning and running, advances run time in
/// fixed steps (so every run of the same plan is identical), and decides
/// success or failure.
/// </summary>
public class RunClock : MonoBehaviour
{
    [Tooltip("Tutorial: a failed run never disqualifies, it returns to planning with the plan kept.")]
    [SerializeField] bool tutorialMode = true;

    [Tooltip("Real seconds to show what went wrong before returning to planning.")]
    [SerializeField] float failPause = 2f;
    [SerializeField, Min(0f)] float boardingGrace = 0.25f;

    /// <summary>When true, a failed run returns to planning by itself after a short pause.</summary>
    public bool TutorialMode { get => tutorialMode; set => tutorialMode = value; }

    public RunState State { get; private set; } = RunState.Planning;

    /// <summary>Seconds since "Run" was pressed.</summary>
    public float RunTime { get; private set; }

    /// <summary>The time shown while planning (for a future timeline scrubber).</summary>
    public float PreviewTime { get; set; }

    public float CurrentTime => State == RunState.Planning ? PreviewTime : RunTime;

    [Tooltip("During an alarm, a guard this close to a crew member (in cells) catches them.")]
    [SerializeField, Min(0f)] float catchDistance = 0.6f;

    public event Action OnRunStarted;
    /// <summary>(success, reason)</summary>
    public event Action<bool, string> OnRunEnded;
    /// <summary>(who was seen, by what) – the first sighting of the run, in levels with an alarm.</summary>
    public event Action<Character, string> OnAlarm;

    // Events for anyone who wants to follow a run (the tests listen to these; the game doesn't know them).
    /// <summary>A crew member took the diamond.</summary>
    public event Action<Character> OnDiamondTaken;
    /// <summary>A door, gate, grate or laser opened (a laser that only switched off for a while counts too).</summary>
    public event Action<Door> OnDoorOpened;
    /// <summary>The safe around the diamond opened.</summary>
    public event Action OnSafeOpened;
    /// <summary>A crew member climbed into the getaway van.</summary>
    public event Action<Character> OnBoarded;

    readonly HashSet<Character> hadDiamond = new HashSet<Character>();
    readonly HashSet<Character> boarded = new HashSet<Character>();
    readonly HashSet<Door> openDoors = new HashSet<Door>();
    readonly List<Guard> chasers = new List<Guard>();   // the guards running after the crew in this alarm
    bool safeWasOpen;

    /// <summary>True once someone was seen in this run (the getaway can still succeed, noisily).</summary>
    public bool AlarmRaised { get; private set; }

    /// <summary>Seconds left to get away before the crew is caught.</summary>
    public float AlarmTimeLeft =>
        AlarmRaised && difficulty != null ? Mathf.Max(0f, alarmStart + difficulty.SecondsToCapture - RunTime) : 0f;

    DifficultySettings difficulty;
    float alarmStart;
    string alarmCause;

    /// <summary>The level's rules: alarm timer, guard running speed and time limit.</summary>
    public void SetDifficulty(DifficultySettings settings) => difficulty = settings;

    HeistWorld world;

    /// <summary>The doors, lasers and terminals. A crew member inside a closed door or a live laser is stopped.</summary>
    public void SetWorld(HeistWorld w) => world = w;

    /// <summary>The doors, safe and panels of this level (null in a scene without them).</summary>
    public HeistWorld World => world;

    [Tooltip("A crew member closer than this (cells) to the middle of a closed door or a live laser is in it.")]
    [SerializeField, Min(0f)] float doorReach = 0.45f;

    readonly List<Character> characters = new List<Character>();
    readonly List<Guard> guards = new List<Guard>();
    readonly List<SecurityCamera> cameras = new List<SecurityCamera>();
    readonly List<Diamond> diamonds = new List<Diamond>();
    readonly List<ExitZone> vans = new List<ExitZone>();

    public void SetActors(IEnumerable<Character> chars, IEnumerable<Guard> gs,
                          IEnumerable<SecurityCamera> cams, IEnumerable<Diamond> ds,
                          IEnumerable<ExitZone> vs)
    {
        characters.Clear(); characters.AddRange(chars);
        guards.Clear(); guards.AddRange(gs);
        cameras.Clear(); cameras.AddRange(cams);
        diamonds.Clear(); diamonds.AddRange(ds);
        vans.Clear(); vans.AddRange(vs);
    }

    void Update()
    {
        if (State == RunState.Planning)
        {
            foreach (Guard g in guards) g.ShowAt(PreviewTime);
            foreach (Character c in characters) c.ShowAt(PreviewTime);
        }
    }

    void FixedUpdate()
    {
        if (State != RunState.Running) return;

        RunTime += Time.fixedDeltaTime;

        foreach (Guard g in guards) g.ShowAt(RunTime);
        foreach (Character c in characters)
        {
            if (c.Simulate(RunTime)) continue;
            End(false, $"{c.DisplayName} was blocked by a wall at second {RunTime:0.0}.");
            return;
        }
        foreach (ExitZone v in vans) v.Simulate(RunTime);
        RaiseRunEvents();

        foreach (Guard g in guards)
            foreach (Character c in characters)
                if (!c.Boarded && !g.IsTalking(RunTime) && !g.IsDistractedBy(c, RunTime) && g.CanSee(c.DocPos) &&
                    (world == null || !world.DoorBlocksSight(g.DocPos, c.DocPos, RunTime)))
                {
                    ReportDetected(c, "the guard");
                    if (State != RunState.Running) return;
                }

        if (CheckDoors()) return;

        if (AlarmRaised && CheckCaught()) return;

        float limit = difficulty != null ? difficulty.RunTimeLimit : 0f;
        // Once everyone is in the van with the diamond the clock has been beaten: the van
        // only needs a moment to drive off the map.
        bool escaping = characters.TrueForAll(c => c.Boarded) && characters.Exists(c => c.HasDiamond);
        if (limit > 0f && RunTime > limit && !escaping)
        {
            End(false, $"Time is up: the crew had to be in the van within {limit:0} seconds.");
            return;
        }

        CheckFinished();
    }

    /// <summary>
    /// Someone walked into a door that is still shut (the run fails), or through a live
    /// laser (the alarm goes off). Plans made on the planning screen avoid both, unless a
    /// later change took away the command that opened the way.
    /// </summary>
    bool CheckDoors()
    {
        if (world == null) return false;
        foreach (Character c in characters)
        {
            if (c.Boarded) continue;
            foreach (Door d in world.Doors)
            {
                if (Vector2.Distance(c.DocPos, d.Cell) > doorReach || !d.Blocks(c.Role, RunTime)) continue;
                if (d.Kind == DoorKind.Laser)
                {
                    ReportDetected(c, "a laser beam");
                    if (State != RunState.Running) return true;
                    continue;
                }
                End(false, $"{c.DisplayName} walked into the closed {d.Title} at second {RunTime:0.0}.");
                return true;
            }
        }
        return false;
    }

    /// <summary>During an alarm: a guard reached someone, or the time to get out ran out.</summary>
    bool CheckCaught()
    {
        foreach (Guard g in guards)
            foreach (Character c in characters)
                if (!c.Boarded && Vector2.Distance(g.DocPos, c.DocPos) <= catchDistance)
                {
                    c.MarkDetected();
                    End(false, $"{alarmCause} {c.DisplayName} was caught by a guard at second {RunTime:0.0}.");
                    return true;
                }

        // Everyone already in the van: they got away, even if it is still driving off.
        if (AlarmTimeLeft > 0f || characters.TrueForAll(c => c.Boarded)) return false;
        End(false, $"{alarmCause} The crew didn't get out in time and was caught at second {RunTime:0.0}.");
        return true;
    }

    public void StartRun()
    {
        if (!PlanLayout.PrepareAll(characters, world)) return;

        RestoreActors();
        RunTime = 0f;
        State = RunState.Running;
        Debug.Log("Run started.");
        OnRunStarted?.Invoke();
    }

    /// <summary>
    /// Called by guards and cameras when a character is seen. In the tutorial this ends
    /// the run at once. In the other levels the first sighting sets off the alarm: every
    /// chasing guard (all of them, or the ChasingGuards nearest to the spot) freezes for
    /// GuardReactionSeconds and then runs to that spot, and the crew has SecondsToCapture
    /// seconds to get away. Every later sighting sends the chasing guards to the new spot:
    /// they follow the last place someone was seen, they don't cut the crew off.
    /// </summary>
    public void ReportDetected(Character c, string seenBy)
    {
        if (State != RunState.Running) return;
        c.MarkDetected();
        string seen = $"{c.DisplayName} was seen by {seenBy} at second {RunTime:0.0}.";

        if (difficulty == null || !difficulty.UsesAlarm)
        {
            End(false, seen);
            return;
        }
        var seenAt = new Vector2Int(Mathf.RoundToInt(c.DocPos.x), Mathf.RoundToInt(c.DocPos.y));
        if (AlarmRaised)
        {
            foreach (Guard g in chasers) g.ChaseTo(RunTime, seenAt);
            return;
        }

        AlarmRaised = true;
        alarmStart = RunTime;
        alarmCause = seen;
        SendCrewToVan(); // first: it decides which doors are really open, and the guards run around the shut ones
        chasers.Clear();
        chasers.AddRange(guards.OrderBy(g => Vector2.Distance(g.DocPos, seenAt)));
        if (difficulty.ChasingGuards > 0 && chasers.Count > difficulty.ChasingGuards)
            chasers.RemoveRange(difficulty.ChasingGuards, chasers.Count - difficulty.ChasingGuards);
        foreach (Guard g in chasers)
            g.RaiseAlarm(RunTime, seenAt, difficulty.GuardChaseSpeed, difficulty.GuardReactionSeconds);
        Debug.Log("ALARM: " + seen);
        OnAlarm?.Invoke(c, seenBy);
    }

    /// <summary>
    /// The alarm: everyone drops the plan and runs for the van. What was not finished by now
    /// never happens, so the doors, cameras and safe keep only the effects of finished commands.
    /// </summary>
    void SendCrewToVan()
    {
        if (world == null || world.Map == null || vans.Count == 0) return;
        world.ClearEffects();
        foreach (Character c in characters)
            foreach (Command cmd in c.Plan)
                if (cmd.Prepared && cmd.Problem == null && cmd.EndTime <= RunTime) cmd.ApplyEffects(c);
        world.ApplyPresses();

        Vector2Int vanCell = world.Map.WorldToDoc(vans[0].transform.position);
        foreach (Character c in characters) c.Flee(RunTime, vanCell);
    }

    void CheckFinished()
    {
        bool haveDiamond = characters.Exists(c => c.HasDiamond);
        bool allBoarded = characters.TrueForAll(c => c.Boarded);

        // Everyone is in the van with the diamond: drive away, and win once it's off the map.
        if (allBoarded && haveDiamond && vans.Count > 0)
        {
            ExitZone van = vans[0];
            van.StartDriving(RunTime);
            if (van.HasLeftMap)
                End(true, AlarmRaised
                    ? $"Noisy getaway in {RunTime:0.0} seconds - the alarm went off."
                    : $"Heist complete in {RunTime:0.0} seconds.");
            return;
        }

        // Otherwise wait until every plan is over (plus time to climb in and for the trigger to register).

        foreach (Character c in characters)
            if (RunTime < c.RunEndTime + c.BoardTime + boardingGrace) return;

        if (!haveDiamond && AlarmRaised) End(false, $"{alarmCause} The crew ran for the van without the diamond.");
        else if (!haveDiamond) End(false, "The plan ended without the diamond.");
        else End(false, "The plan ended before everyone got into the getaway van.");
    }

    public void CompleteOnlineRun(float time, bool alarm)
    {
        State = RunState.Ended;
        RunTime = time;
        AlarmRaised = alarm;
    }

    void End(bool success, string reason)
    {
        State = RunState.Ended;
        Debug.Log((success ? "SUCCESS: " : "FAILED: ") + reason);
        OnRunEnded?.Invoke(success, reason);

        if (!success && tutorialMode) StartCoroutine(ReturnToPlanningSoon());
    }

    IEnumerator ReturnToPlanningSoon()
    {
        yield return new WaitForSecondsRealtime(failPause);
        if (State == RunState.Ended) ResetToPlanning();
    }

    /// <summary>Back to planning at second 0. The plan itself is kept.</summary>
    public void ResetToPlanning()
    {
        StopAllCoroutines();
        State = RunState.Planning;
        RunTime = 0f;
        PreviewTime = 0f;
        RestoreActors();
    }

    /// <summary>Compares this step with the last one and announces what changed (see the events above).</summary>
    void RaiseRunEvents()
    {
        foreach (Character c in characters)
        {
            if (c.HasDiamond && hadDiamond.Add(c)) OnDiamondTaken?.Invoke(c);
            if (c.Boarded && boarded.Add(c)) OnBoarded?.Invoke(c);
        }
        if (world == null) return;
        foreach (Door d in world.Doors)
        {
            if (d.Kind == DoorKind.Vent) continue;
            bool open = d.IsOpenAt(RunTime);
            if (open && openDoors.Add(d)) OnDoorOpened?.Invoke(d);
            else if (!open) openDoors.Remove(d);
        }
        bool safeOpen = world.Safe != null && world.Safe.IsOpenAt(RunTime);
        if (safeOpen && !safeWasOpen) OnSafeOpened?.Invoke();
        safeWasOpen = safeOpen;
    }

    void RestoreActors()
    {
        AlarmRaised = false;
        hadDiamond.Clear();
        boarded.Clear();
        openDoors.Clear();
        safeWasOpen = false;
        foreach (Diamond d in diamonds) d.ResetState();
        foreach (ExitZone v in vans) v.ResetState();
        foreach (SecurityCamera cam in cameras) cam.ResetState();
        foreach (Guard g in guards)
        {
            g.ClearAlarm();
            g.ShowAt(0f);
        }
        foreach (Character c in characters) c.ResetState();
    }
}
