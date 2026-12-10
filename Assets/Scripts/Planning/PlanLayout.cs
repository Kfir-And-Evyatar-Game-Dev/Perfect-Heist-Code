using System.Collections.Generic;

/// <summary>
/// Lays out the whole crew's plans together. One character's walk can depend on a door
/// another one opens, and the time that door opens depends on that character's own walk,
/// so the plans are laid out, the doors and guards are updated from them, and this is
/// repeated until nothing changes any more.
/// </summary>
public static class PlanLayout
{
    /// <summary>Enough for a chain of a few doors opened by different characters.</summary>
    const int MaxRounds = 8;

    /// <summary>Returns false when some command can't be placed at all (for example, no path).</summary>
    public static bool PrepareAll(IList<Character> crew, HeistWorld world)
    {
        bool ok = true;
        string lastKey = null;
        for (int round = 0; round < MaxRounds; round++)
        {
            ok = true;
            foreach (Character c in crew) ok &= c.PreparePlan();
            if (world == null) return ok;

            world.ClearEffects();
            foreach (Character c in crew)
                foreach (Command cmd in c.Plan)
                    if (cmd.Prepared && cmd.Problem == null) cmd.ApplyEffects(c);
            world.ApplyPlates(crew);

            string key = world.EffectsKey();
            if (key == lastKey) break;
            lastKey = key;
        }
        MarkLaserProblems(crew, world);
        return ok;
    }

    const float LaserCheckStep = 0.05f;

    /// <summary>
    /// Someone who stands still in a laser's cell (waiting, picking the lock next to it...)
    /// while it turns back on would set off the alarm: that command is marked red.
    /// </summary>
    static void MarkLaserProblems(IList<Character> crew, HeistWorld world)
    {
        foreach (Character c in crew)
            foreach (Command cmd in c.Plan)
            {
                if (!cmd.Prepared || cmd is MoveCommand) continue;
                Door door = world.DoorAt(cmd.StartCell);
                if (door == null || door.Kind != DoorKind.Laser) continue;
                for (float t = cmd.StartTime; t <= cmd.EndTime; t += LaserCheckStep)
                    if (door.Blocks(c.Role, t))
                    {
                        cmd.MarkProblem($"The laser turns on at second {t:0.0} while {c.DisplayName} stands in it. Keep it off longer or be quicker.");
                        break;
                    }
            }
    }
}
