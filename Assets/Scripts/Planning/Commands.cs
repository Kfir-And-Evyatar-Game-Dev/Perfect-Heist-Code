using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One step in a character's plan, placed on the timeline.
/// Times are seconds from the moment "Run" is pressed. Positions are document
/// coordinates (x right, y down), the same as in the level design document.
/// </summary>
public abstract class Command
{
    public float StartTime { get; private set; }
    public Vector2Int StartCell { get; private set; }
    public Vector2Int EndCell { get; protected set; }
    public abstract float Duration { get; }
    public float EndTime => StartTime + Duration;

    /// <summary>Set once the run clock has passed StartTime and Begin() was called.</summary>
    public bool Begun { get; set; }

    /// <summary>True when the last Prepare() placed this command on the timeline.</summary>
    public bool Prepared { get; set; }

    /// <summary>
    /// Why this command won't work where it now stands in the plan (for example, the
    /// door is still shut, or the character is too far away), or null when it is fine.
    /// The planning screen refuses a new command with a problem, and shows older ones in red.
    /// </summary>
    public string Problem { get; protected set; }

    /// <summary>Short text for the timeline UI.</summary>
    public abstract string Label { get; }

    /// <summary>
    /// Places the command on the timeline after the previous one.
    /// Returns false if the command can't be carried out at all (for example, no path).
    /// </summary>
    public virtual bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        StartTime = startTime;
        StartCell = fromCell;
        EndCell = fromCell;
        Problem = null;
        return true;
    }

    /// <summary>Where the character is, <paramref name="localTime"/> seconds into this command.</summary>
    public virtual Vector2 PositionAt(float localTime) => StartCell;

    /// <summary>Called once, when the run clock reaches StartTime.</summary>
    public virtual void Begin(Character character) { }

    /// <summary>
    /// Writes what this command changes in the level (a door that opens at EndTime, a guard
    /// who stops to talk) into the HeistWorld. Called by PlanLayout after every change to the plan.
    /// </summary>
    public virtual void ApplyEffects(Character character) { }

    /// <summary>
    /// The point the character faces while doing this command, <paramref name="t"/> being run time
    /// (document coordinates), or null to keep facing the way it walked.
    /// </summary>
    public virtual Vector2? LookAt(float t) => null;

    /// <summary>True for work the character does on something (a lock, a panel...): it shows a progress bar.</summary>
    public virtual bool IsAction => false;

    /// <summary>True when the two cells are the same or side by side (not diagonal).</summary>
    protected static bool NextTo(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) <= 1;
}

/// <summary>Walk to a cell along the shortest path around walls and closed doors.</summary>
public class MoveCommand : Command
{
    // A door must be open from the moment the character starts to enter its cell until it
    // has left it: half a step before and after the step that reaches its middle.
    const float HalfStep = 0.5f;
    const int MinPathCells = 2;                 // a path needs a start and an end

    public readonly Vector2Int Target;
    List<Vector2Int> path;
    float speed;

    public MoveCommand(Vector2Int target) { Target = target; }

    public override string Label => "Walk";

    public override float Duration => path == null ? 0f : (path.Count - 1) / speed;

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        speed = character.Speed;
        HeistWorld world = character.World;
        CharacterRole role = character.Role;

        if (world == null)
        {
            path = map.FindPath(fromCell, Target);
        }
        else
        {
            path = map.FindPath(fromCell, Target, (cell, steps) =>
                world.Blocks(cell, role, startTime + (steps - HalfStep) / speed) ||
                world.Blocks(cell, role, startTime + (steps + HalfStep) / speed));

            if (path == null)
            {
                // No open way yet: take the way through the doors that can still be opened,
                // and say which one is in the way. Vents stay closed to everyone but the Sneak.
                path = map.FindPath(fromCell, Target, (cell, steps) =>
                    world.DoorAt(cell) is Door d && (d.Kind == DoorKind.Vent || d.Kind == DoorKind.Grate) &&
                    role != CharacterRole.Sneak);
                if (path != null) Problem = FirstClosedDoor(world, role, startTime);
            }
        }
        if (path == null) return false;
        EndCell = Target;
        return true;
    }

    string FirstClosedDoor(HeistWorld world, CharacterRole role, float startTime)
    {
        for (int i = 1; i < path.Count; i++)
        {
            float arrive = startTime + i / speed;
            Door door = world.DoorAt(path[i]);
            if (door != null && door.Blocks(role, arrive))
            {
                string shut = $"The {door.Title} at ({door.Cell.x},{door.Cell.y}) is still shut at second {arrive:0.0}.";
                float opens = door.NextOpening(arrive);
                return float.IsInfinity(opens)
                    ? shut + " Nobody opens it - add a Pick lock / Open command."
                    : shut + $" It opens at second {opens:0.0} - add a wait of {opens - arrive:0.0}s first.";
            }
        }
        return "The way is shut at that time.";
    }

    public override Vector2 PositionAt(float localTime)
    {
        if (path == null || path.Count < MinPathCells) return StartCell;
        return GridMath.PointOnPath(path, localTime * speed);
    }
}

/// <summary>Stand still for a number of seconds.</summary>
public class WaitCommand : Command
{
    public readonly float Seconds;
    public WaitCommand(float seconds) { Seconds = seconds; }
    public override string Label => $"Wait {Seconds:0.#}s";
    public override float Duration => Seconds;
}

/// <summary>Hacker ability: switch off a security camera for a while. Works from anywhere.</summary>
public class DisableCameraCommand : Command
{
    public readonly SecurityCamera Camera;
    public readonly float Seconds;

    public DisableCameraCommand(SecurityCamera camera, float seconds)
    {
        Camera = camera;
        Seconds = seconds;
    }

    public override string Label => "Cam off";
    public override float Duration => 0f;

    public override void Begin(Character character) => Camera.DisableFor(Seconds);

    /// <summary>The planning screen shows the camera switched off at this time too.</summary>
    public override void ApplyEffects(Character character) => Camera.PlanOff(StartTime, Seconds);
}

/// <summary>
/// Pick up the diamond (standing on it), or a clue (on or next to the note or screen):
/// the clue is read and told to the whole crew by radio; a note goes into the pocket.
/// </summary>
public class PickupCommand : Command
{
    public override string Label => "Pick up";
    public override float Duration => 1f;
    public override bool IsAction => true;

    Vector2Int item;

    public override Vector2? LookAt(float t) => item;

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        Safe safe = character.World?.Safe;
        if (safe != null && fromCell == safe.Cell && !safe.IsOpenAt(startTime))
            Problem = "The safe is still closed then. Open it first (Open safe), or wait.";
        HeistWorld world = character.World;
        item = fromCell;
        if (world == null || fromCell == world.DiamondCell) return true;
        SafeClue clue = world.ClueNear(fromCell);
        if (clue != null) item = clue.cell;
        else Problem = "There's nothing to pick up here. Stand on the diamond, or next to a note or screen with a clue.";
        return true;
    }

    public override void Begin(Character character)
    {
        if (character.World != null && StartCell != character.World.DiamondCell) return; // a clue: read, see ClueNoteView
        Safe safe = character.World?.Safe;
        if (safe != null && !safe.IsOpenAt(StartTime))
        {
            Debug.Log($"{character.DisplayName} tried to take the diamond, but the safe is closed.", character);
            return;
        }
        character.TryPickup();
    }

    /// <summary>Taking the diamond unlocks the exit doors that open from inside.</summary>
    public override void ApplyEffects(Character character)
    {
        HeistWorld world = character.World;
        if (world == null || world.DiamondCell != StartCell) return;
        if (world.Safe != null && !world.Safe.IsOpenAt(StartTime)) return;
        world.DiamondTakenAt(EndTime);
    }
}

/// <summary>
/// Open the safe, standing on or next to it. Without a code it is cracked (the Burglar is
/// fast). With a code, the code chosen in the code window is typed in: the right one opens
/// the safe, a wrong one sets off the alarm at once.
/// </summary>
public class SafeCommand : Command
{
    Vector2Int safeCell;

    public override bool IsAction => true;
    public override Vector2? LookAt(float t) => safeCell;
    /// <summary>The code typed in (null when the safe has no code).</summary>
    public readonly string Code;
    float seconds;

    public SafeCommand(string code) { Code = code; }

    public override string Label => Code == null ? "Crack safe" : "Code " + Code;
    public override float Duration => seconds;

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        HeistWorld world = character.World;
        Safe safe = world?.Safe;
        if (safe == null)
        {
            Problem = "There is no safe in this level.";
            return true;
        }
        safeCell = safe.Cell;
        DifficultySettings rules = world.Settings;
        if (safe.NeedsCode) seconds = rules.CodeSeconds;
        else seconds = character.Role == CharacterRole.Burglar ? rules.SafeSecondsBurglar : rules.SafeSecondsOthers;
        if (!NextTo(fromCell, safe.Cell)) Problem = $"{character.DisplayName} must stand at the safe first.";
        return true;
    }

    public override void ApplyEffects(Character character)
    {
        Safe safe = character.World.Safe;
        if (safe.Accepts(Code)) safe.OpenAt(EndTime);
    }

    public override void Begin(Character character)
    {
        HeistWorld world = character.World;
        if (world?.Safe == null || world.Safe.Accepts(Code)) return;
        world.RaiseAlarm?.Invoke(character, "the safe's alarm - wrong code");
    }
}

/// <summary>
/// Open a locked door (anyone; the Burglar is much faster) or a service door (Technician
/// only), standing next to it. The door stays open from the end of the command.
/// </summary>
public class OpenDoorCommand : Command
{
    public readonly Door Door;

    public override bool IsAction => true;
    public override Vector2? LookAt(float t) => Door.Cell;
    float seconds;

    public OpenDoorCommand(Door door) { Door = door; }

    public override string Label => Door.Kind == DoorKind.Lock ? "Pick lock" : Door.Kind == DoorKind.Grate ? "Grate off" : "Open door";
    public override float Duration => seconds;

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        DifficultySettings rules = character.World.Settings;
        bool burglar = character.Role == CharacterRole.Burglar;

        switch (Door.Kind)
        {
            case DoorKind.Lock:
                seconds = burglar ? rules.LockSecondsBurglar : rules.LockSecondsOthers;
                break;
            case DoorKind.Service:
                seconds = rules.ServiceDoorSeconds;
                if (character.Role != CharacterRole.Technician) Problem = "Only the Technician can open a service door.";
                break;
            case DoorKind.Grate:
                seconds = rules.ServiceDoorSeconds;
                if (character.Role != CharacterRole.Technician) Problem = "Only the Technician can unscrew a grate.";
                break;
            case DoorKind.DualGate:
                seconds = 0f;
                Problem = "The double gate opens only when two crew members stand on its two plates within a second.";
                break;
            case DoorKind.Exit:
                seconds = 0f;
                Problem = "This exit opens only from inside, once the diamond is taken.";
                break;
            default:
                seconds = 0f;
                Problem = $"A {Door.Title} can't be opened like a door.";
                break;
        }
        if (Problem == null && !NextTo(fromCell, Door.Cell))
            Problem = $"{character.DisplayName} must stand next to the {Door.Title} first.";
        return true;
    }

    public override void ApplyEffects(Character character)
    {
        Door.AddWork(StartTime, EndTime);
        Door.OpenAt(EndTime);
    }
}

/// <summary>Anyone at a security terminal: after a few seconds every laser goes off for good.</summary>
public class TerminalCommand : Command
{
    public readonly Vector2Int Terminal;

    public override bool IsAction => true;
    public override Vector2? LookAt(float t) => Terminal;
    float seconds;

    public TerminalCommand(Vector2Int terminal) { Terminal = terminal; }

    public override string Label => "Terminal";
    public override float Duration => seconds;

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        seconds = character.World.Settings.TerminalSeconds;
        if (!NextTo(fromCell, Terminal))
            Problem = $"{character.DisplayName} must stand at the terminal first.";
        return true;
    }

    public override void ApplyEffects(Character character)
    {
        foreach (Door d in character.World.Doors)
            if (d.Kind == DoorKind.Laser) d.OpenAt(EndTime);
    }
}

/// <summary>Technician ability: cut the power of a laser next to him. It stays off for a while.</summary>
public class LaserOffCommand : Command
{
    /// <summary>Seconds of work at the laser's control box.</summary>
    const float WorkSeconds = 1f;

    public readonly Door Laser;
    float offSeconds;

    public LaserOffCommand(Door laser) { Laser = laser; }

    public override bool IsAction => true;
    public override Vector2? LookAt(float t) => Laser.Cell;

    public override string Label => "Laser off";
    public override float Duration => WorkSeconds;

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        offSeconds = character.World.Settings.LaserOffSeconds;
        if (character.Role != CharacterRole.Technician) Problem = "Only the Technician can cut a laser.";
        else if (!NextTo(fromCell, Laser.Cell)) Problem = "The Technician must stand next to the laser first.";
        return true;
    }

    public override void ApplyEffects(Character character) => Laser.OpenAt(EndTime, offSeconds);
}

/// <summary>
/// Impostor ability: walk up to a guard and keep him talking. He stops on his patrol and
/// looks only at her, so he sees no one else in front of him and doesn't report her.
/// </summary>
public class DistractCommand : Command
{
    public override bool IsAction => true;
    public override Vector2? LookAt(float t) => Guard.PositionAt(t);

    /// <summary>How close (cells) the Impostor must be to the guard when she starts talking.</summary>
    const float Reach = 2f;

    public readonly Guard Guard;
    float seconds;

    public DistractCommand(Guard guard) { Guard = guard; }

    public override string Label => "Distract";
    public override float Duration => seconds;

    /// <summary>When she comes this close (cells) on her way to him, the guard stops walking and waits for her.</summary>
    const float CallReach = 3f;
    const float CallCheckStep = 0.05f;

    float stopFrom;     // when the guard stops and turns to her

    const float TooClose = 0.6f;     // cells: closer than this she steps aside to talk face to face
    const float StepAsideSeconds = 0.4f;

    /// <summary>She talks where she stands, or first takes a step aside (EndCell) when she is on top of him.</summary>
    public override Vector2 PositionAt(float localTime) =>
        Vector2.Lerp(StartCell, EndCell, Mathf.Clamp01(localTime / StepAsideSeconds));

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        seconds = character.World.Settings.DistractSeconds;

        // On her way to him: the first moment she is close enough to call him over. From then on
        // he stands and waits for her, so a walking guard can be caught too.
        stopFrom = startTime;
        for (float s = ApproachStart(character); s < startTime; s += CallCheckStep)
            if (Vector2.Distance(character.PositionAt(s), Guard.PositionAt(s, this)) <= CallReach &&
                CanSee(character, map, character.PositionAt(s), Guard.PositionAt(s, this), s))
            {
                stopFrom = s;
                break;
            }

        // Walked right onto the guard: she takes a step aside, so they stand face to face.
        Vector2 guardAt = Guard.PositionAt(stopFrom, this);
        EndCell = fromCell;
        if (Vector2.Distance(guardAt, fromCell) < TooClose)
        {
            float best = -1f;
            foreach (Vector2Int step in new[] { Vector2Int.down, Vector2Int.left, Vector2Int.right, Vector2Int.up })
            {
                Vector2Int cell = fromCell + step;
                if (!map.IsWalkable(cell) || character.World.Blocks(cell, character.Role, startTime)) continue;
                float d = Vector2.Distance(guardAt, cell);
                if (d > best)
                {
                    best = d;
                    EndCell = cell;
                }
            }
        }

        if (character.Role != CharacterRole.Impostor) Problem = "Only the Impostor can distract a guard.";
        else if (Vector2.Distance(guardAt, fromCell) > Reach)
            Problem = $"The Impostor must end up within {Reach:0} cells of the guard. Walk closer to him or wait for him.";
        else if (!CanSee(character, map, fromCell, guardAt, stopFrom))
            Problem = "The Impostor can't talk to the guard through a wall. Walk to where he can see her.";
        return true;
    }

    /// <summary>She and the guard can see each other: no wall or closed door between them.</summary>
    static bool CanSee(Character character, MapBuilder map, Vector2 her, Vector2 guard, float t) =>
        map.HasLineOfSight(her, guard) &&
        (character.World == null || !character.World.DoorBlocksSight(her, guard, t));

    public override void ApplyEffects(Character character) =>
        Guard.AddDistraction(StartTime, seconds, character, stopFrom, ApproachStart(character), this);

    /// <summary>
    /// When she starts walking up to the guard: the start of the walks and waits right
    /// before this command. She looks like she belongs, so he doesn't report her on the way.
    /// </summary>
    float ApproachStart(Character character)
    {
        int i = character.Plan.IndexOf(this);
        float from = StartTime;
        for (int k = i - 1; k >= 0; k--)
        {
            Command before = character.Plan[k];
            if (!(before is MoveCommand) && !(before is WaitCommand)) break;
            from = before.StartTime;
        }
        return from;
    }
}

/// <summary>
/// Anyone: press the button on a control panel of the double gate. The gate opens only when
/// both panels are pressed by two crew members at most a second apart (HeistWorld.ApplyPresses).
/// </summary>
public class PressPanelCommand : Command
{
    public readonly Vector2Int Panel;

    public PressPanelCommand(Vector2Int panel) { Panel = panel; }

    public override string Label => "Press";
    public override float Duration => 1f;
    public override bool IsAction => true;
    public override Vector2? LookAt(float t) => Panel;

    public override bool Prepare(Character character, MapBuilder map, float startTime, Vector2Int fromCell)
    {
        base.Prepare(character, map, startTime, fromCell);
        if (!HeistWorld.CanReach(fromCell, Panel)) Problem = "Stand on or next to the panel first.";
        return true;
    }

    public override void ApplyEffects(Character character)
    {
        int panel = character.World.PanelIndex(Panel);
        if (panel >= 0) character.World.AddPress(panel, StartTime, character);
    }
}
