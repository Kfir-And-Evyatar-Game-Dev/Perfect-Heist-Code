using NUnit.Framework;

/// <summary>Unit tests for how two online players share the crew (CrewShare).</summary>
public class CrewShareTests
{
    [TestCase(2, 1)]   // Jewelry Store: 1 and 1
    [TestCase(3, 2)]   // Museum: 2 and 1
    [TestCase(4, 2)]   // Bank: 2 and 2
    public void MaxPerPlayer_IsHalfTheCrewRoundedUp(int teamSize, int expected)
    {
        Assert.AreEqual(expected, CrewShare.MaxPerPlayer(teamSize));
    }

    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void MaxPerPlayer_AlwaysLeavesARobberForThePartner(int teamSize)
    {
        Assert.Less(CrewShare.MaxPerPlayer(teamSize), teamSize);
    }

    [TestCase(2, "1 robber each")]
    [TestCase(3, "One player takes 2, the other 1")]
    [TestCase(4, "2 robbers each")]
    public void Describe_TellsTheRule(int teamSize, string expected)
    {
        Assert.AreEqual(expected, CrewShare.Describe(teamSize));
    }
}
