using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// One solution plan for every level, as a player could enter it with the planning buttons.
/// Each test picks the crew in the menus, writes the plans, presses Run and checks that the
/// crew gets away with the diamond without setting off the alarm (three stars).
/// They prove that every level can be solved; the bots of part C start from these plans.
/// </summary>
public class SolutionPlanTests : HeistRoutes
{
    const float RunTimeout = 120f;   // real seconds
    const int SceneStartFrames = 5;    // until the level is built and ready
    const int TimelineSeconds = 40;    // how much of the guards' walk a failure message lists
    const float TestTimeScale = 4f;  // the run is deterministic, so it may play faster

    bool ended, success, alarm;
    string endMessage;

    [UnityTest]
    public IEnumerator JewelryStore_TechnicianAndSneak_BackDoor()
    {
        yield return StartLevel("Jewelry Store", CharacterRole.Technician, CharacterRole.Sneak);
        JewelryRoute();
        yield return RunAndExpectCleanWin();
    }

    [UnityTest]
    public IEnumerator Museum_ImpostorBurglarHacker_FrontDoor()
    {
        yield return StartLevel("Museum", CharacterRole.Impostor, CharacterRole.Burglar, CharacterRole.Hacker);
        MuseumRoute();
        yield return RunAndExpectCleanWin();
    }

    [UnityTest]
    public IEnumerator Bank_FourCrew_BackRoute()
    {
        yield return StartLevel("Bank", CharacterRole.Impostor, CharacterRole.Sneak, CharacterRole.Technician, CharacterRole.Hacker);
        BankRoute();
        yield return RunAndExpectCleanWin();
    }

    // ---- Helpers ----

    IEnumerator StartLevel(string title, params CharacterRole[] crew)
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return null;
        Click(title);
        yield return null;
        yield return null;
        foreach (CharacterRole role in crew)
        {
            Click(CharacterCatalog.Get(role).name);
            yield return null;
            Click("Add to crew");
            yield return null;
        }
        Click("Start planning  >");
        for (int i = 0; i < SceneStartFrames; i++) yield return null;

        ended = success = alarm = false;
        endMessage = null;
        spawner = Object.FindFirstObjectByType<LevelSpawner>();
        Assert.IsNotNull(spawner, $"{title}: no LevelSpawner in the scene.");
        Assert.AreEqual(crew.Length, spawner.Characters.Count);
        foreach (Character c in spawner.Characters) c.Plan.Clear();
    }

    IEnumerator RunAndExpectCleanWin()
    {
        RunClock clock = spawner.Clock;
        Assert.IsTrue(PlanLayout.PrepareAll(spawner.Characters, spawner.World), "Some command has no path.\n" + Timeline());
        string problems = string.Join("\n", spawner.Characters.SelectMany(c => c.Plan
            .Where(cmd => cmd.Problem != null)
            .Select(cmd => $"{c.DisplayName} {cmd.Label} at {cmd.StartTime:0.0}s: {cmd.Problem}")));
        Assert.IsEmpty(problems, "The plan has red steps.\n" + Timeline());

        clock.OnRunEnded += (ok, message) => { ended = true; success = ok; endMessage = message; };
        clock.OnAlarm += (who, why) => alarm = true;
        float oldScale = Time.timeScale;
        Time.timeScale = TestTimeScale;
        clock.StartRun();
        float start = Time.realtimeSinceStartup;
        while (!ended && Time.realtimeSinceStartup - start < RunTimeout) yield return null;
        Time.timeScale = oldScale;

        Assert.IsTrue(ended, "The run never ended.\n" + Timeline());
        Assert.IsTrue(success, $"The heist failed: {endMessage}\n" + Timeline());
        Assert.IsFalse(alarm, $"The heist succeeded only after an alarm: {endMessage}\n" + Timeline());
    }

    /// <summary>Every command with its times, to see what to fix when a plan fails.</summary>
    string Timeline()
    {
        var sb = new StringBuilder();
        foreach (Character c in spawner.Characters)
        {
            sb.Append(c.DisplayName).Append(':');
            foreach (Command cmd in c.Plan)
                sb.Append($" [{cmd.Label} {cmd.StartTime:0.0}-{cmd.EndTime:0.0} {cmd.EndCell}{(cmd.Problem != null ? " RED" : "")}]");
            sb.AppendLine();
        }
        foreach (Guard g in spawner.Guards)
        {
            sb.Append(g.name).Append(" by second:");
            for (int s = 0; s <= TimelineSeconds; s++)
            {
                Vector2 p = g.PositionAt(s);
                sb.Append($" {s}:({p.x:0.#},{p.y:0.#})");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    static void Click(string label)
    {
        Button button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .First(item => item.GetComponentsInChildren<Text>()
                .Any(text => text.text == label && text.GetComponentInParent<Button>() == item));
        Assert.IsTrue(button.interactable, $"The button '{label}' is disabled.");
        button.onClick.Invoke();
    }
}
