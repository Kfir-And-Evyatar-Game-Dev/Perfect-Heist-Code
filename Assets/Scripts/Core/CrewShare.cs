/// <summary>How the two players of an online heist share the crew.</summary>
public static class CrewShare
{
    public const int Players = 2;

    /// <summary>
    /// The most robbers one player may take: half of the crew, rounded up. So a crew of 2 is
    /// shared 1 and 1, a crew of 4 is shared 2 and 2, and in a crew of 3 whoever takes a second robber first has 2.
    /// </summary>
    public static int MaxPerPlayer(int teamSize) => (teamSize + Players - 1) / Players;

    /// <summary>The rule in words, for the crew screen.</summary>
    public static string Describe(int teamSize)
    {
        int most = MaxPerPlayer(teamSize), rest = teamSize - most;
        return most == rest ? $"{most} robber{(most == 1 ? "" : "s")} each" : $"One player takes {most}, the other {rest}";
    }
}
