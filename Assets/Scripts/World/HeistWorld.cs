using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The things in a level that the crew's commands act on: doors, vents, lasers,
/// security terminals and guards, plus the level's rules. Made by the LevelSpawner
/// and handed to every character, so a command can ask "is this door open then?".
/// </summary>
public class HeistWorld
{
    public readonly List<Door> Doors = new List<Door>();
    public readonly List<Vector2Int> Terminals = new List<Vector2Int>();
    public readonly List<Guard> Guards = new List<Guard>();
    public readonly List<Character> Crew = new List<Character>();
    public readonly List<SwingDoor> SwingDoors = new List<SwingDoor>();
    public readonly List<SecurityCamera> Cameras = new List<SecurityCamera>();
    public DifficultySettings Settings { get; }

    /// <summary>The safe around the diamond, or null when the diamond lies free (tutorial).</summary>
    public Safe Safe { get; set; }

    /// <summary>Sets off the alarm during the run (who, by what). Given by the LevelSpawner (RunClock.ReportDetected).</summary>
    public System.Action<Character, string> RaiseAlarm { get; set; }

    /// <summary>A crew member closer than this (cells) to a clue can read it.</summary>
    const float ClueReach = 1.5f;

    /// <summary>Where the diamond lies ('$').</summary>
    public Vector2Int DiamondCell { get; set; }

    /// <summary>The two control panels ('p') of the double gate, in two different rooms.</summary>
    public readonly List<Vector2Int> Panels = new List<Vector2Int>();

    /// <summary>The two panels must be pressed by two different crew members at most this many seconds apart.</summary>
    public const float PressWindow = 1f;

    /// <summary>A press on a panel, written by PressPanelCommand.</summary>
    struct Press
    {
        public int panel;
        public float time;
        public Character by;
    }

    readonly List<Press> presses = new List<Press>();

    public HeistWorld(DifficultySettings settings) { Settings = settings; }

    public int PanelIndex(Vector2Int cell) => Panels.IndexOf(cell);

    public void AddPress(int panel, float time, Character by) =>
        presses.Add(new Press { panel = panel, time = time, by = by });

    /// <summary>
    /// Opens the double gates at the first moment when the two panels have both been pressed,
    /// by two different crew members, at most PressWindow seconds apart.
    /// Called by PlanLayout after the commands have written their presses.
    /// </summary>
    public void ApplyPresses()
    {
        float open = float.PositiveInfinity;
        foreach (Press a in presses)
            foreach (Press b in presses)
                if (a.panel != b.panel && a.by != b.by && Mathf.Abs(a.time - b.time) <= PressWindow)
                    open = Mathf.Min(open, Mathf.Max(a.time, b.time));
        if (float.IsInfinity(open)) return;
        foreach (Door d in Doors)
            if (d.Kind == DoorKind.DualGate) d.OpenAt(open);
    }

    /// <summary>The diamond is taken at time t: the exit doors that open from inside unlock.</summary>
    public void DiamondTakenAt(float t)
    {
        foreach (Door d in Doors)
            if (d.Kind == DoorKind.Exit) d.OpenAt(t);
    }

    /// <summary>True when someone in the crew comes close enough to read the clue before time t.</summary>
    public bool ClueFoundBefore(SafeClue clue, IList<Character> crew, float t) =>
        FirstReading(clue, crew, out float when, out _) && when <= t;

    /// <summary>
    /// The first moment anyone in the crew reads the clue, and who: someone picks it up
    /// (Pick up on or next to it). The crew talk by radio, so a clue one of them reads is
    /// known to all of them from that moment.
    /// </summary>
    public bool FirstReading(SafeClue clue, IList<Character> crew, out float when, out Character who)
    {
        when = float.PositiveInfinity;
        who = null;
        foreach (Character c in crew)
            foreach (Command cmd in c.Plan)
                if (cmd is PickupCommand && cmd.Prepared && cmd.Problem == null &&
                    CanReach(cmd.StartCell, clue.cell) && cmd.EndTime < when)
                {
                    when = cmd.EndTime;
                    who = c;
                }
        return who != null;
    }

    /// <summary>True when someone standing in this cell can read or take what lies on the other one.</summary>
    public static bool CanReach(Vector2Int from, Vector2Int item) => Vector2.Distance(from, item) <= ClueReach;

    /// <summary>The clue that someone standing in this cell would pick up, or null.</summary>
    public SafeClue ClueNear(Vector2Int cell)
    {
        if (Settings == null || Settings.Clues == null) return null;
        foreach (SafeClue clue in Settings.Clues)
            if (CanReach(cell, clue.cell)) return clue;
        return null;
    }

    /// <summary>
    /// True when a closed solid door (locked, service, double gate, exit, or a swinging door
    /// nobody stands in, or a grate still screwed on) is between the two points at time t: guards
    /// and cameras can't see through it. Vents, unscrewed grates and lasers let sight through.
    /// </summary>
    public bool DoorBlocksSight(Vector2 from, Vector2 to, float t)
    {
        if (Map == null) return false;
        List<Vector2Int> closed = ClosedDoorsAt(t);
        return closed.Count > 0 && !Map.HasLineOfSight(from, to, closed);
    }

    /// <summary>
    /// The cells of the solid doors that are shut at time t, which block sight like walls.
    /// The list is reused: read it before the next call.
    /// </summary>
    public List<Vector2Int> ClosedDoorsAt(float t)
    {
        closedDoors.Clear();
        foreach (Door d in Doors)
        {
            if (d.Kind == DoorKind.Vent || d.Kind == DoorKind.Laser) continue;   // a grate counts until it is unscrewed
            if (!d.IsOpenAt(t)) closedDoors.Add(d.Cell);
        }
        foreach (SwingDoor s in SwingDoors)
            if (!s.IsOpenAt(t)) closedDoors.Add(s.Cell);
        return closedDoors;
    }

    /// <summary>The time on the screen now (the planning preview or the run), set by the level.</summary>
    public System.Func<float> Now { get; set; }

    /// <summary>The doors shut at the time on the screen, for drawing what guards and cameras see.</summary>
    public List<Vector2Int> ClosedDoorsNow() => Now == null ? null : ClosedDoorsAt(Now());

    readonly List<Vector2Int> closedDoors = new List<Vector2Int>();

    /// <summary>The map, for sight lines past closed doors.</summary>
    public MapBuilder Map { get; set; }

    public Door DoorAt(Vector2Int cell) => Doors.Find(d => d.Cell == cell);

    public bool IsTerminal(Vector2Int cell) => Terminals.Contains(cell);

    /// <summary>True when a character with this role can't be in the cell at time t.</summary>
    public bool Blocks(Vector2Int cell, CharacterRole role, float t)
    {
        Door door = DoorAt(cell);
        return door != null && door.Blocks(role, t);
    }

    /// <summary>
    /// True when a crew member running for the van can't pass the cell. Shut doors are kicked
    /// open on the way (the alarm is on anyway); vents and grates still let only the Sneak through.
    /// </summary>
    public bool BlocksFleeing(Vector2Int cell, CharacterRole role)
    {
        Door door = DoorAt(cell);
        if (door == null) return false;
        if (door.Kind == DoorKind.Vent || door.Kind == DoorKind.Grate) return role != CharacterRole.Sneak;
        return false;
    }

    /// <summary>
    /// True when a guard can't be in the cell at time t. The same doors hold him back as the crew:
    /// a door is shut until someone opens it, and vents and grates are too narrow for him.
    /// Lasers don't stop him (they only raise the alarm, and it is already raised when he runs).
    /// </summary>
    public bool BlocksGuard(Vector2Int cell, float t)
    {
        Door door = DoorAt(cell);
        if (door == null || door.Kind == DoorKind.Laser) return false;
        if (door.Kind == DoorKind.Vent || door.Kind == DoorKind.Grate) return true;
        return !door.IsOpenAt(t);
    }

    /// <summary>Clears what the last plan opened or distracted, before the plan is laid out again.</summary>
    public void ClearEffects()
    {
        foreach (Door d in Doors) d.ClearOpenings();
        foreach (Guard g in Guards) g.ClearDistractions();
        foreach (SecurityCamera c in Cameras) c.ClearPlannedOff();
        Safe?.ClearOpenings();
        presses.Clear();
    }

    /// <summary>A summary of every opening and distraction, to see when laying out the plan has settled.</summary>
    public string EffectsKey()
    {
        var sb = new System.Text.StringBuilder();
        foreach (Door d in Doors) sb.Append(d.OpeningsKey()).Append('|');
        foreach (Guard g in Guards) sb.Append(g.DistractionsKey()).Append('|');
        if (Safe != null) sb.Append(Safe.OpeningsKey());
        return sb.ToString();
    }
}
