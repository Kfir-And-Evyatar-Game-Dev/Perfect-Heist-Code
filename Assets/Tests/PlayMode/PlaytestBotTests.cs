using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Both bots use legal commands on the same routes. Only their scheduling policy differs.
public class PlaytestBotTests : HeistRoutes
{
    enum Study { Camera, Safe, Distraction, Escape, Deadline }

    // Indexes in LevelInfo.All.
    const int TutorialLevel = 0, JewelryLevel = 1, MuseumLevel = 2, BankLevel = 3;
    const float TestTimeScale = 16f;
    const float UiTimeout = 10f, RunTimeout = 45f;   // real seconds
    const float SampleStep = 0.05f;                  // seconds between checks along a walk
    // What the fixed-wait bot waits, in seconds, and the smallest wait of the tutorial's Sneak.
    const float FixedCameraWait = 3f, FixedDistractionWait = 2f, SneakWait = 6f;
    const float CameraOffLead = 0.25f;               // the camera goes off this long before the Sneak enters its view
    const int SneakCrossingStep = 2;                 // the step of the tutorial's Sneak that crosses the camera's view
    const float LateAlarmLead = 5f;                  // the late alarm comes this long before the plan ends

    abstract class Bot
    {
        public abstract float Schedule(float fixedWait, float coordinatedWait);
    }

    // Wait for a fixed cue or for the supporting character's action to finish.
    sealed class FixedWaitBot : Bot
    {
        public override float Schedule(float fixedWait, float coordinatedWait) => fixedWait;
    }

    // Work backwards from a partner's action and overlap movement with support.
    sealed class CoordinatedBot : Bot
    {
        public override float Schedule(float fixedWait, float coordinatedWait) => Mathf.Max(0, coordinatedWait);
    }

    [UnityTest] public IEnumerator TutorialCamera() => Sweep(Study.Camera, TutorialLevel, new[]{6,8,10}, 4);
    [UnityTest] public IEnumerator JewelrySafe() => Sweep(Study.Safe, JewelryLevel, new[]{8,10,12}, 3);
    [UnityTest] public IEnumerator MuseumDistraction() => Sweep(Study.Distraction, MuseumLevel, new[]{3,5,7}, 4);
    [UnityTest] public IEnumerator MuseumEscape() => Sweep(Study.Escape, MuseumLevel, new[]{6,8,10}, 2);
    [UnityTest] public IEnumerator BankDeadline() => Sweep(Study.Deadline, BankLevel, new[]{50,55,60}, 2);

    IEnumerator Sweep(Study study, int levelIndex, int[] values, int cases)
    {
        var session = Resources.Load<HeistSession>(HeistSession.ResourcePath);
        var level = LevelInfo.All[levelIndex];
        var crew = levelIndex == TutorialLevel ? new[]{CharacterRole.Hacker, CharacterRole.Sneak} :
                   levelIndex == JewelryLevel ? new[]{CharacterRole.Technician, CharacterRole.Sneak} :
                   levelIndex == MuseumLevel ? new[]{CharacterRole.Impostor, CharacterRole.Burglar, CharacterRole.Hacker} :
                                     new[]{CharacterRole.Impostor, CharacterRole.Sneak, CharacterRole.Technician, CharacterRole.Hacker};
        float oldScale = Time.timeScale;
        try
        {
            Time.timeScale = TestTimeScale;
            foreach (int value in values)
            foreach (Bot bot in new Bot[]{new FixedWaitBot(), new CoordinatedBot()})
            for (int variant = 0; variant < cases; variant++)
            {
                session.ChooseLevel(level);
                session.SetCrew(crew);
                session.GuidesSkipped = true;
                yield return SceneManager.LoadSceneAsync(level.sceneName);
                yield return null;
                spawner = UnityEngine.Object.FindFirstObjectByType<LevelSpawner>();
                if (study == Study.Camera)
                {
                    // The guide clears demo commands once the planning screen becomes ready.
                    var ui = UnityEngine.Object.FindFirstObjectByType<PlanningUI>();
                    float deadline = Time.realtimeSinceStartup + UiTimeout;
                    while (!ui.Ready && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.IsTrue(ui.Ready, "Tutorial planning UI did not initialize");
                    yield return null;
                }
                Assert.AreEqual(crew.Length, spawner.Characters.Count);
                foreach (var actor in spawner.Characters) actor.Plan.Clear();
                var rules = spawner.Difficulty;
                string original = JsonUtility.ToJson(rules);
                try
                {
                    if (study == Study.Camera) rules.CameraDisableSeconds = value;
                    if (study == Study.Safe) rules.SafeSecondsOthers = value;
                    if (study == Study.Distraction) rules.DistractSeconds = value;
                    if (study == Study.Escape) rules.SecondsToCapture = value;
                    if (study == Study.Deadline) rules.RunTimeLimit = value;
                    BuildPlan(study, bot, variant);
                    yield return Observe(study, value, bot, variant);
                }
                finally { JsonUtility.FromJsonOverwrite(original, rules); }
            }
        }
        finally { Time.timeScale = oldScale; }
    }

    void BuildPlan(Study study, Bot bot, int variant)
    {
        if (study == Study.Camera)
        {
            spawner.ApplyDemoPlan();
            var sneak = Crew(CharacterRole.Sneak);
            sneak.Plan[1] = new WaitCommand(SneakWait + variant);
            Prepare();
            // Switch the camera off just before the Sneak enters its visible radius.
            var camera = spawner.Cameras[0];
            float entry = 0;
            while (entry < sneak.PlanEndTime)
            {
                Vector2 position = sneak.PositionAt(entry);
                if (Vector2.Distance(position, camera.Cell) < camera.Radius &&
                    spawner.Map.HasLineOfSight(camera.Cell, position)) break;
                entry += SampleStep;
            }
            Assert.Less(entry, sneak.PlanEndTime, "Route must cross the camera's view");
            Crew(CharacterRole.Hacker).Plan[0] = new WaitCommand(bot.Schedule(FixedCameraWait, entry - CameraOffLead));
        }
        else if (study == Study.Safe || study == Study.Deadline)
        {
            if (study == Study.Safe) JewelryRoute(); else BankRoute();
            Prepare();
            var tech = Crew(CharacterRole.Technician);
            var sneak = Crew(CharacterRole.Sneak);
            var door = tech.Plan.OfType<OpenDoorCommand>().Last();
            // Fixed policy starts the approach after support finishes. Coordinated policy
            // uses the route's known rendezvous wait and overlaps the two approaches.
            float rendezvous = ((WaitCommand)sneak.Plan[1]).Seconds;
            sneak.Plan[1] = new WaitCommand(bot.Schedule(door.EndTime + 1, rendezvous) + variant);
        }
        else
        {
            MuseumRoute();
            Prepare();
            var talk = Crew(CharacterRole.Impostor).Plan.OfType<DistractCommand>().First();
            var burglar = Crew(CharacterRole.Burglar);
            // Align the closest pass on the entrance walk with the middle of the conversation.
            MoveCommand walk = burglar.Plan.OfType<MoveCommand>().First();
            float approach = 0, closest = float.PositiveInfinity;
            Vector2 guardCell = talk.Guard.PositionAt(talk.StartTime);
            for (float t = 0; t <= walk.Duration; t += SampleStep)
            {
                float distance = Vector2.Distance(walk.PositionAt(t), guardCell);
                if (distance >= closest) continue;
                closest = distance;
                approach = t;
            }
            burglar.Plan[0] = new WaitCommand(bot.Schedule(FixedDistractionWait, talk.StartTime + talk.Duration * Numbers.Half - approach)
                + (study == Study.Distraction ? variant : 0));
        }
        Prepare();
    }

    void Prepare() => Assert.IsTrue(PlanLayout.PrepareAll(spawner.Characters, spawner.World), "Route has no path");

    IEnumerator Observe(Study study, int value, Bot bot, int variant)
    {
        var clock = spawner.Clock;
        bool ended = false, won = false;
        float alarm = -1, diamond = -1, boarded = -1, end = -1;
        int aboard = 0;
        string reason = "";
        clock.OnAlarm += (who, why) => alarm = clock.RunTime;
        clock.OnDiamondTaken += who => diamond = clock.RunTime;
        clock.OnBoarded += who => { aboard++; boarded = clock.RunTime; };
        clock.OnRunEnded += (success, why) => { ended = true; won = success; end = clock.RunTime; reason = why; };
        Character subject = study == Study.Distraction || study == Study.Escape ? Crew(CharacterRole.Burglar) : Crew(CharacterRole.Sneak);
        float crossing = study == Study.Distraction ? subject.Plan.OfType<MoveCommand>().First().EndTime :
                         study == Study.Camera ? subject.Plan[SneakCrossingStep].EndTime : -1;
        // Controlled alarm at the same points of progression, using the clock's normal detection API.
        float trigger = study != Study.Escape ? float.PositiveInfinity :
                        variant == 0 ? subject.Plan.OfType<OpenDoorCommand>().First().StartTime :
                        subject.PlanEndTime - LateAlarmLead;
        bool triggered = false;
        clock.StartRun();
        float timeout = Time.realtimeSinceStartup + RunTimeout;
        var tick = new WaitForFixedUpdate();
        while (!ended && Time.realtimeSinceStartup < timeout)
        {
            if (!triggered && !clock.AlarmRaised && clock.RunTime >= trigger)
            {
                triggered = true;
                clock.ReportDetected(subject, "controlled playtest sighting");
            }
            yield return tick;
        }
        Assert.IsTrue(ended, "Playtest run timed out");
        Assert.IsNotEmpty(subject.Plan, "Scene initialization discarded the bot's plan");
        bool crossed = crossing >= 0 && end > crossing && (alarm < 0 || alarm > crossing);
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "PLAYTEST|{0}|{1}|{2}|{3}|{4}|{5:F2}|{6:F2}|{7:F2}|{8}|{9:F2}|{10}|{11}|{12}",
            study,value,bot.GetType().Name,variant,won,alarm,diamond,boarded,aboard,end,crossed,triggered,reason));
    }
}
