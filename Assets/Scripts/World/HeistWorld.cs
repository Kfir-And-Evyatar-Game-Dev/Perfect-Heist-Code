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

    public HeistWorld(DifficultySettings settings) { Settings = settings; }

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
