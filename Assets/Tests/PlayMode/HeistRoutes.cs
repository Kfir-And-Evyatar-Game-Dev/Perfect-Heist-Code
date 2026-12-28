using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public abstract class HeistRoutes
{
    // The plans below are solutions of the maps: their cells and waits are the data of each route.
    const int CorridorCameraRounds = 6;   // enough to keep the cameras off until the Sneak is back

    protected LevelSpawner spawner;
    /// <summary>Where the van stands: the routes end there. A placement study may move it.</summary>
    protected Vector2Int Van = new Vector2Int(18, 12);
    protected static Vector2Int C(int x, int y) => new Vector2Int(x, y);

    protected Character Crew(CharacterRole role) => spawner.Characters.Single(c => c.Role == role);

    Door Door(int x, int y) => spawner.World.DoorAt(C(x, y)) ?? throw new AssertionException($"No door at ({x},{y}).");

    Guard GuardAt(Vector2Int cell) =>
        spawner.Guards.OrderBy(g => Vector2.Distance(g.PositionAt(0f), cell)).First();

    SecurityCamera CameraAt(Vector2Int cell) =>
        spawner.Cameras.OrderBy(cam => Vector2.Distance(cam.Cell, cell)).First();

    static void Plan(Character c, params Command[] commands) => c.Plan.AddRange(commands);

    protected void JewelryRoute()
    {
        Character tech = Crew(CharacterRole.Technician), sneak = Crew(CharacterRole.Sneak);

        // The Technician opens the service door; the Sneak goes up the service corridor,
        // through the vent, cracks the safe, takes the diamond and comes back the same way.
        Plan(tech,
             new MoveCommand(C(17, 12)),
             new OpenDoorCommand(Door(17, 11)),
             new MoveCommand(Van));
        Plan(sneak,
             new MoveCommand(C(17, 12)),
             new WaitCommand(2.5f),
             new MoveCommand(C(15, 2)),
             new SafeCommand(null),
             new MoveCommand(C(15, 1)),
             new PickupCommand(),
             new MoveCommand(Van));
    }

    protected void MuseumRoute()
    {
        Character impostor = Crew(CharacterRole.Impostor), burglar = Crew(CharacterRole.Burglar), hacker = Crew(CharacterRole.Hacker);
        Guard g2 = GuardAt(C(4, 9));
        SecurityCamera galleryCam = CameraAt(C(6, 1));

        // The Impostor keeps G2 talking while the Burglar slips in, and again when he leaves.
        Plan(impostor,
             new MoveCommand(C(4, 10)),
             new DistractCommand(g2),
             new WaitCommand(45.5f),
             new DistractCommand(g2),
             new MoveCommand(Van));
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
             new MoveCommand(Van));
        // The Hacker stays outside and blinds the gallery camera on the way in and out.
        Plan(hacker,
             new WaitCommand(20.5f),
             new DisableCameraCommand(galleryCam, spawner.CameraOffSeconds),
             new WaitCommand(25.5f),
             new DisableCameraCommand(galleryCam, spawner.CameraOffSeconds),
             new MoveCommand(Van));
    }

    protected void BankRoute()
    {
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
             new MoveCommand(Van));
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
             new MoveCommand(Van));
        // The Sneak crawls through the vent, types the code and brings the diamond back.
        Plan(sneak,
             new MoveCommand(C(17, 12)),
             new WaitCommand(8f),
             new MoveCommand(C(15, 2)),
             new SafeCommand("3917"),
             new MoveCommand(C(15, 1)),
             new PickupCommand(),
             new WaitCommand(2.5f),
             new MoveCommand(Van));
        // The Hacker waits at the van and keeps the corridor cameras off, five seconds at a time.
        var steps = new List<Command> { new MoveCommand(Van), new WaitCommand(2.9f) };
        SecurityCamera[] corridor = { CameraAt(C(17, 3)), CameraAt(C(14, 5)) };
        for (int round = 0; round < CorridorCameraRounds; round++)
        {
            if (round > 0) steps.Add(new WaitCommand(spawner.CameraOffSeconds));
            foreach (SecurityCamera cam in corridor) steps.Add(new DisableCameraCommand(cam, spawner.CameraOffSeconds));
        }
        Plan(hacker, steps.ToArray());
    }
}
