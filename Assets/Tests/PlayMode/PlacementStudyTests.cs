using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Placement study: the same heist routes are played with the objects in other places,
// and an alarm is set off at fixed points of the heist. The log lines (PLACE|...) are
// collected into a table, and the placements are chosen from it.
[Category("PlacementStudy")]
public class PlacementStudyTests : HeistRoutes
{
    // A placement: where the van stands. Each level is played once with each.
    static readonly Vector2Int[] VanCells = { new Vector2Int(18, 12), new Vector2Int(14, 12), new Vector2Int(10, 12) };

    // When the alarm goes off, as a part of the diamond carrier's plan. 1 = just after he takes the diamond.
    static readonly float[] AlarmPoints = { 0.25f, 0.5f, 0.75f, 1f };
    const float AfterDiamond = 0.5f;            // seconds after the pickup, for the last point
    const float TimeScale = 16f;
    // Indexes in LevelInfo.All.
    const int JewelryLevel = 1, MuseumLevel = 2, BankLevel = 3;
    const int MovedGuard = 3;
    const float RealTimeout = 45f;

    [UnityTest] public IEnumerator JewelryPlacements() => Study(JewelryLevel);
    [UnityTest] public IEnumerator MuseumPlacements() => Study(MuseumLevel);
    [UnityTest] public IEnumerator BankPlacements() => Study(BankLevel);

    // Round 2, the Museum: ways to make a getaway after the alarm possible. Van stays at (18,12).
    [UnityTest] public IEnumerator MuseumGuardRules()
    {
        var session = Resources.Load<HeistSession>(HeistSession.ResourcePath);
        var level = LevelInfo.All[MuseumLevel];
        DifficultySettings rules = null;
        string original = null;
        float oldScale = Time.timeScale;
        try
        {
            Time.timeScale = TimeScale;
            foreach (string variant in new[] { "baseline", "two-chase", "freeze-3s", "g3-moved", "all-three" })
            {
                bool twoChase = variant == "two-chase" || variant == "all-three";
                bool freeze = variant == "freeze-3s" || variant == "all-three";
                moveGuard3 = variant == "g3-moved" || variant == "all-three";
                setRules = r =>
                {
                    if (rules == null) { rules = r; original = JsonUtility.ToJson(r); }
                    JsonUtility.FromJsonOverwrite(original, r);
                    if (twoChase) r.ChasingGuards = TwoChasers;
                    if (freeze) r.GuardReactionSeconds = LongFreeze;
                };
                variantName = variant;
                yield return Play(session, level, MuseumLevel, VanCells[0], null, 0f);
                foreach (CharacterRole seen in new[] { Carrier(MuseumLevel), Helper(MuseumLevel) })
                foreach (float point in AlarmPoints)
                    yield return Play(session, level, MuseumLevel, VanCells[0], seen, point);
            }
        }
        finally
        {
            Time.timeScale = oldScale;
            if (rules != null) JsonUtility.FromJsonOverwrite(original, rules);
            setRules = null;
            moveGuard3 = false;
            variantName = "van";
            SceneManager.sceneLoaded -= moveVan;
        }
    }

    const int TwoChasers = 2;
    const float LongFreeze = 3f;
    // Guard 3 leaves the service corridor and walks the small room east of the lobby.
    static readonly Vector2Int Guard3From = new Vector2Int(17, 1), Guard3To = new Vector2Int(10, 9), Guard3End = new Vector2Int(14, 9);
    const float Guard3Period = 8f;
    bool moveGuard3;
    Action<DifficultySettings> setRules;
    string variantName = "van";

    static CharacterRole[] CrewFor(int level) =>
        level == JewelryLevel ? new[] { CharacterRole.Technician, CharacterRole.Sneak } :
        level == MuseumLevel ? new[] { CharacterRole.Impostor, CharacterRole.Burglar, CharacterRole.Hacker } :
                     new[] { CharacterRole.Impostor, CharacterRole.Sneak, CharacterRole.Technician, CharacterRole.Hacker };

    // Who carries the diamond, and a helper who may be the one seen instead.
    static CharacterRole Carrier(int level) => level == MuseumLevel ? CharacterRole.Burglar : CharacterRole.Sneak;
    static CharacterRole Helper(int level) => level == JewelryLevel ? CharacterRole.Technician : CharacterRole.Impostor;

    IEnumerator Study(int levelIndex)
    {
        var session = Resources.Load<HeistSession>(HeistSession.ResourcePath);
        var level = LevelInfo.All[levelIndex];
        float oldScale = Time.timeScale;
        try
        {
            Time.timeScale = TimeScale;
            foreach (Vector2Int van in VanCells)
            {
                // One quiet run, then an alarm at each point, once on the carrier and once on the helper.
                yield return Play(session, level, levelIndex, van, null, 0f);
                foreach (CharacterRole seen in new[] { Carrier(levelIndex), Helper(levelIndex) })
                foreach (float point in AlarmPoints)
                    yield return Play(session, level, levelIndex, van, seen, point);
            }
        }
        finally
        {
            Time.timeScale = oldScale;
            SceneManager.sceneLoaded -= moveVan;
        }
    }

    Vector2Int vanTarget;
    UnityEngine.Events.UnityAction<Scene, LoadSceneMode> moveVan;

    // Runs after the scene's Awake and before the LevelSpawner's Start, which reads the layout.
    void MoveVanInLayout(Scene scene, LoadSceneMode mode)
    {
        var map = UnityEngine.Object.FindFirstObjectByType<MapBuilder>();
        if (map == null) return;
        FieldInfo field = typeof(MapBuilder).GetField("layout", BindingFlags.NonPublic | BindingFlags.Instance);
        string[] rows = ((string)field.GetValue(map)).Replace("\r", "").Split('\n');
        for (int y = 0; y < rows.Length; y++) rows[y] = rows[y].Replace('X', '.');
        Put(rows, vanTarget, 'X');
        if (moveGuard3)
        {
            Assert.AreEqual('3', rows[Guard3From.y][Guard3From.x], "Guard 3 is not where the study expects");
            Put(rows, Guard3From, '.');
            Put(rows, Guard3To, '3');
            var spawnerHere = UnityEngine.Object.FindFirstObjectByType<LevelSpawner>();
            var routes = (System.Collections.Generic.List<GuardRoute>)typeof(LevelSpawner)
                .GetField("guardRoutes", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(spawnerHere);
            GuardRoute g3 = routes.Find(r => r.guardNumber == MovedGuard);
            g3.patrolEnd = Guard3End;
            g3.period = Guard3Period;
        }
        field.SetValue(map, string.Join("\n", rows));
    }

    static void Put(string[] rows, Vector2Int cell, char ch)
    {
        char[] row = rows[cell.y].ToCharArray();
        row[cell.x] = ch;
        rows[cell.y] = new string(row);
    }

    IEnumerator Play(HeistSession session, LevelInfo level, int levelIndex, Vector2Int van, CharacterRole? seen, float point)
    {
        vanTarget = van;
        Van = van;
        if (moveVan == null) moveVan = MoveVanInLayout;
        SceneManager.sceneLoaded -= moveVan;
        SceneManager.sceneLoaded += moveVan;

        session.ChooseLevel(level);
        session.SetCrew(CrewFor(levelIndex));
        session.GuidesSkipped = true;
        yield return SceneManager.LoadSceneAsync(level.sceneName);
        yield return null;
        SceneManager.sceneLoaded -= moveVan;

        spawner = UnityEngine.Object.FindFirstObjectByType<LevelSpawner>();
        setRules?.Invoke(spawner.Difficulty);
        Assert.AreEqual(1, spawner.Vans.Count);
        Assert.AreEqual(van, spawner.Map.WorldToDoc(spawner.Vans[0].transform.position), "Van was not moved");
        foreach (Character c in spawner.Characters) c.Plan.Clear();
        if (levelIndex == JewelryLevel) JewelryRoute(); else if (levelIndex == MuseumLevel) MuseumRoute(); else BankRoute();
        Assert.IsTrue(PlanLayout.PrepareAll(spawner.Characters, spawner.World), "Route has no path");

        Character carrier = Crew(Carrier(levelIndex));
        float pickup = carrier.Plan.OfType<PickupCommand>().Last().EndTime;
        float trigger = seen == null ? float.PositiveInfinity :
                        point >= 1f ? pickup + AfterDiamond : carrier.PlanEndTime * point;
        Character subject = seen == null ? null : Crew(seen.Value);

        var clock = spawner.Clock;
        bool ended = false, won = false, triggered = false;
        float alarm = -1, end = -1;
        int aboard = 0;
        string reason = "";
        clock.OnAlarm += (who, why) => alarm = clock.RunTime;
        clock.OnBoarded += who => aboard++;
        clock.OnRunEnded += (success, why) => { ended = true; won = success; end = clock.RunTime; reason = why; };
        clock.StartRun();
        float timeout = Time.realtimeSinceStartup + RealTimeout;
        var tick = new WaitForFixedUpdate();
        while (!ended && Time.realtimeSinceStartup < timeout)
        {
            if (!triggered && subject != null && !clock.AlarmRaised && clock.RunTime >= trigger)
            {
                triggered = true;
                clock.ReportDetected(subject, "placement study sighting");
            }
            yield return tick;
        }
        Assert.IsTrue(ended, "Placement run timed out");

        string outcome = won ? (alarm < 0 ? "quiet-win" : "noisy-win")
                       : reason.Contains("caught by") ? "caught"
                       : reason.Contains("in time") ? "too-slow"
                       : reason.Contains("without the diamond") ? "fled-safe"
                       : "other";
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "PLACE|{0}|{10}=({1},{2})|{3}|{4}|{5:F2}|{6:F2}|{7}|{8}|{9}",
            level.sceneName, van.x, van.y, seen == null ? "none" : seen.Value.ToString(),
            seen == null ? "-" : point >= 1f ? "after-diamond" : point.ToString("0.00", CultureInfo.InvariantCulture),
            alarm, end, aboard, outcome, reason.Replace('|', '/'), variantName));
    }
}
