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
    public DifficultySettings Settings { get; }

    /// <summary>The safe around the diamond, or null when the diamond lies free (tutorial).</summary>
    public Safe Safe { get; set; }

    /// <summary>Sets off the alarm during the run (who, by what). Given by the LevelSpawner (RunClock.ReportDetected).</summary>
    public System.Action<Character, string> RaiseAlarm { get; set; }

    /// <summary>A crew member closer than this (cells) to a clue can read it.</summary>
    const float ClueReach = 1.5f;
    const float ClueCheckStep = 0.1f;      // seconds between two checked positions

    /// <summary>Where the diamond lies ('$').</summary>
    public Vector2Int DiamondCell { get; set; }

    /// <summary>The two pressure plates ('p') of the double gate.</summary>
    public readonly List<Vector2Int> Plates = new List<Vector2Int>();

    /// <summary>The two plates must be pressed by two different crew members within this many seconds.</summary>
    public const float PlateWindow = 1f;
    const float PlateReach = 0.3f;              // cells from the plate's middle that count as standing on it
    const float PlateCheckStep = 0.05f;

    public HeistWorld(DifficultySettings settings) { Settings = settings; }

    /// <summary>
    /// Opens the double gates at the first moment when one crew member stands on one plate and
    /// another one stands on the other plate, at most PlateWindow seconds apart.
    /// Called by PlanLayout after the commands have written their effects.
    /// </summary>
    public void ApplyPlates(IList<Character> crew)
    {
        if (Plates.Count < 2 || !Doors.Exists(d => d.Kind == DoorKind.DualGate)) return;
        float end = 0f;
        foreach (Character c in crew) end = Mathf.Max(end, c.PlanEndTime);

        var lastOn = new float[crew.Count, 2];
        for (int i = 0; i < crew.Count; i++) lastOn[i, 0] = lastOn[i, 1] = float.NegativeInfinity;

        for (float t = 0f; t <= end + PlateCheckStep; t += PlateCheckStep)
        {
            for (int i = 0; i < crew.Count; i++)
            {
                Vector2 pos = crew[i].PositionAt(t);
                for (int k = 0; k < 2; k++)
                    if (Vector2.Distance(pos, Plates[k]) <= PlateReach) lastOn[i, k] = t;
            }
            for (int i = 0; i < crew.Count; i++)
                for (int j = 0; j < crew.Count; j++)
                    if (i != j && lastOn[i, 0] >= t - PlateWindow && lastOn[j, 1] >= t - PlateWindow)
                    {
                        foreach (Door d in Doors)
                            if (d.Kind == DoorKind.DualGate) d.OpenAt(t);
                        return;
                    }
        }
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
    /// The first moment anyone in the crew reads the clue, and who. The crew talk by radio,
    /// so a clue one of them reads is known to all of them from that moment.
    /// </summary>
    public bool FirstReading(SafeClue clue, IList<Character> crew, out float when, out Character who)
    {
        when = float.PositiveInfinity;
        who = null;
        foreach (Character c in crew)
            for (float s = 0f; s <= c.PlanEndTime + ClueCheckStep && s < when; s += ClueCheckStep)
                if (Vector2.Distance(c.PositionAt(s), clue.cell) <= ClueReach)
                {
                    when = s;
                    who = c;
                    break;
                }
        return who != null;
    }

    public Door DoorAt(Vector2Int cell) => Doors.Find(d => d.Cell == cell);

    public bool IsTerminal(Vector2Int cell) => Terminals.Contains(cell);

    /// <summary>True when a character with this role can't be in the cell at time t.</summary>
    public bool Blocks(Vector2Int cell, CharacterRole role, float t)
    {
        Door door = DoorAt(cell);
        return door != null && door.Blocks(role, t);
    }

    /// <summary>Clears what the last plan opened or distracted, before the plan is laid out again.</summary>
    public void ClearEffects()
    {
        foreach (Door d in Doors) d.ClearOpenings();
        foreach (Guard g in Guards) g.ClearDistractions();
        Safe?.ClearOpenings();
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
