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

    public HeistWorld(DifficultySettings settings) { Settings = settings; }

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
    }

    /// <summary>A summary of every opening and distraction, to see when laying out the plan has settled.</summary>
    public string EffectsKey()
    {
        var sb = new System.Text.StringBuilder();
        foreach (Door d in Doors) sb.Append(d.OpeningsKey()).Append('|');
        foreach (Guard g in Guards) sb.Append(g.DistractionsKey()).Append('|');
        return sb.ToString();
    }
}
