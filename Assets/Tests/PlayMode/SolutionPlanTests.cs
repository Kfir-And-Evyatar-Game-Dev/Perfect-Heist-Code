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
public class SolutionPlanTests
{
    const float RunTimeout = 120f;   // real seconds
    const float TestTimeScale = 4f;  // the run is deterministic, so it may play faster

    LevelSpawner spawner;
    bool ended, success, alarm;
    string endMessage;

    static Vector2Int C(int x, int y) => new Vector2Int(x, y);

    [UnityTest]
    public IEnumerator JewelryStore_TechnicianAndSneak_BackDoor()
    {
        yield return StartLevel("Jewelry Store", CharacterRole.Technician, CharacterRole.Sneak);
        Character tech = Crew(CharacterRole.Technician), sneak = Crew(CharacterRole.Sneak);

        // The Technician opens the service door; the Sneak goes up the service corridor,
        // through the vent, cracks the safe, takes the diamond and comes back the same way.
        Plan(tech,
             new MoveCommand(C(17, 12)),
             new OpenDoorCommand(Door(17, 11)),
             new MoveCommand(C(18, 12)));
        Plan(sneak,
             new MoveCommand(C(17, 12)),
             new WaitCommand(2.5f),
             new MoveCommand(C(15, 2)),
             new SafeCommand(null),
             new MoveCommand(C(15, 1)),
             new PickupCommand(),
             new MoveCommand(C(18, 12)));
        yield return RunAndExpectCleanWin();
    }

    [UnityTest]
    public IEnumerator Museum_ImpostorBurglarHacker_FrontDoor()
    {
        yield return StartLevel("Museum", CharacterRole.Impostor, CharacterRole.Burglar, CharacterRole.Hacker);
        Character impostor = Crew(CharacterRole.Impostor), burglar = Crew(CharacterRole.Burglar), hacker = Crew(CharacterRole.Hacker);
        Guard g2 = GuardAt(C(4, 9));
        SecurityCamera galleryCam = CameraAt(C(6, 1));

        // The Impostor keeps G2 talking while the Burglar slips in, and again when he leaves.
        Plan(impostor,
             new MoveCommand(C(4, 10)),
             new DistractCommand(g2),
             new WaitCommand(45.5f),
             new DistractCommand(g2),
             new MoveCommand(C(18, 12)));
        // The Burglar opens the security office behind G1's back, reads the code's first half
        // on the terminal screen and turns every laser off there, then crosses the gallery.
        Plan(burglar,
             new WaitCommand(2f),
             new MoveCommand(C(2, 5)),
             new OpenDoorCommand(Door(2, 4)),
             new MoveCommand(C(1, 2)),
             new PickupCommand(),
             new TerminalCommand(C(1, 1)),
             new MoveCommand(C(11, 2)),
             new OpenDoorCommand(Door(12, 2)),
             new MoveCommand(C(15, 2)),
             new SafeCommand("4815"),
             new MoveCommand(C(15, 1)),
             new PickupCommand(),
             new MoveCommand(C(11, 2)),
             new WaitCommand(9.5f),
             new MoveCommand(C(18, 12)));
        // The Hacker stays outside and blinds the gallery camera on the way in and out.
        Plan(hacker,
             new WaitCommand(20.5f),
             new DisableCameraCommand(galleryCam, spawner.CameraOffSeconds),
             new WaitCommand(25.5f),
             new DisableCameraCommand(galleryCam, spawner.CameraOffSeconds),
             new MoveCommand(C(18, 12)));
        yield return RunAndExpectCleanWin();
    }

    [UnityTest]
    public IEnumerator Bank_FourCrew_BackRoute()
    {
        yield return StartLevel("Bank", CharacterRole.Impostor, CharacterRole.Sneak, CharacterRole.Technician, CharacterRole.Hacker);
        Character impostor = Crew(CharacterRole.Impostor), sneak = Crew(CharacterRole.Sneak);
        Character tech = Crew(CharacterRole.Technician), hacker = Crew(CharacterRole.Hacker);
        Guard g3 = GuardAt(C(17, 1));

        // The Technician opens the service door and unscrews the grate over the vent.
        Plan(tech,
             new MoveCommand(C(17, 12)),
             new OpenDoorCommand(Door(17, 11)),
             new WaitCommand(2f),
             new MoveCommand(C(17, 2)),
             new OpenDoorCommand(Door(16, 2)),
             new MoveCommand(C(18, 12)));
        // The Impostor keeps G3 talking in the storage room while the others use his corridor.
        Plan(impostor,
             new MoveCommand(C(17, 12)),
             new WaitCommand(2f),
             new MoveCommand(C(16, 9)),
             new DistractCommand(g3),
             new DistractCommand(g3),
             new DistractCommand(g3),
             new DistractCommand(g3),
             new DistractCommand(g3),
             new DistractCommand(g3),
             new MoveCommand(C(18, 12)));
        // The Sneak crawls through the vent, types the code and brings the diamond back.
        Plan(sneak,
             new MoveCommand(C(17, 12)),
             new WaitCommand(8f),
             new MoveCommand(C(15, 2)),
             new SafeCommand("3917"),
             new MoveCommand(C(15, 1)),
             new PickupCommand(),
             new WaitCommand(2.5f),
             new MoveCommand(C(18, 12)));
        // The Hacker waits at the van and keeps the corridor cameras off, five seconds at a time.
        var steps = new List<Command> { new MoveCommand(C(18, 12)), new WaitCommand(2.9f) };
        SecurityCamera[] corridor = { CameraAt(C(17, 3)), CameraAt(C(17, 8)), CameraAt(C(14, 5)) };
        for (int round = 0; round < 6; round++)
        {
            if (round > 0) steps.Add(new WaitCommand(spawner.CameraOffSeconds));
            foreach (SecurityCamera cam in corridor) steps.Add(new DisableCameraCommand(cam, spawner.CameraOffSeconds));
        }
        Plan(hacker, steps.ToArray());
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
        for (int i = 0; i < 5; i++) yield return null;

        ended = success = alarm = false;
        endMessage = null;
        spawner = Object.FindFirstObjectByType<LevelSpawner>();
        Assert.IsNotNull(spawner, $"{title}: no LevelSpawner in the scene.");
        Assert.AreEqual(crew.Length, spawner.Characters.Count);
        foreach (Character c in spawner.Characters) c.Plan.Clear();
    }

    Character Crew(CharacterRole role) => spawner.Characters.Single(c => c.Role == role);

    Door Door(int x, int y) => spawner.World.DoorAt(C(x, y)) ?? throw new AssertionException($"No door at ({x},{y}).");

    Guard GuardAt(Vector2Int cell) =>
        spawner.Guards.OrderBy(g => Vector2.Distance(g.PositionAt(0f), cell)).First();

    SecurityCamera CameraAt(Vector2Int cell) =>
        spawner.Cameras.OrderBy(cam => Vector2.Distance(cam.Cell, cell)).First();

    static void Plan(Character c, params Command[] commands) => c.Plan.AddRange(commands);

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
            for (int s = 0; s <= 40; s++)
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
