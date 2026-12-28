using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The choices of the current play session, carried from scene to scene:
/// the chosen heist, the chosen crew, attempts and the last run time.
/// It is an asset (Resources/HeistSession), not a static object: ScreenBootstrap
/// loads it once and hands it to the screens and the level that need it.
/// It only holds data; loading scenes is SceneFlow's job, saving is PlayerProgress's.
/// </summary>
[CreateAssetMenu(menuName = "Perfect Heist/Heist Session")]
public class HeistSession : ScriptableObject
{
    public const string ResourcePath = "HeistSession";

    // Runtime state only: nothing here is saved into the asset file.
    [NonSerialized] LevelInfo currentLevel = LevelInfo.Tutorial;
    [NonSerialized] readonly List<CharacterRole> team = new List<CharacterRole>();

    public LevelInfo CurrentLevel => currentLevel ?? LevelInfo.Tutorial;
    public IReadOnlyList<CharacterRole> Team => team;
    public bool IsOnlineHeist { get; set; }
    public int Attempts { get; private set; }
    public float LastRunTime { get; set; }

    /// <summary>True when the last successful run set off the alarm (two stars at most).</summary>
    public bool LastRunHadAlarm { get; set; }

    /// <summary>Set by the "Skip tutorial" button: no more guide steps for the rest of this session.</summary>
    public bool GuidesSkipped { get; set; }

    /// <summary>Set by the "Story" button, so the opening plays even though it was seen.</summary>
    public bool ReplayOpening { get; set; }

    /// <summary>
    /// Back to a fresh session. Called when the game starts, because in the editor
    /// (with domain reload off) an asset keeps its values from the previous Play.
    /// </summary>
    public void Clear()
    {
        IsOnlineHeist = false;
        currentLevel = LevelInfo.Tutorial;
        team.Clear();
        Attempts = 0;
        LastRunTime = 0f;
        LastRunHadAlarm = false;
        GuidesSkipped = false;
        ReplayOpening = false;
    }

    /// <summary>A new heist was picked: its crew and attempts start from zero.</summary>
    public void ChooseLevel(LevelInfo level)
    {
        IsOnlineHeist = false;
        currentLevel = level;
        team.Clear();
        Attempts = 0;
    }

    public void SetCrew(IEnumerable<CharacterRole> crew)
    {
        team.Clear();
        team.AddRange(crew);
    }

    public void RecordAttempt() => Attempts++;
}
