using NUnit.Framework;
using UnityEngine;

/// <summary>Unit tests for picking the walking picture and for the guard's turn (WalkMath).</summary>
public class WalkMathTests
{
    [Test]
    public void ViewFor_WalkingDownTheMap_ShowsFront()
    {
        Assert.AreEqual(FacingView.Front, WalkMath.ViewFor(new Vector2(0f, 1f), out bool flip));
        Assert.IsFalse(flip);
    }

    [Test]
    public void ViewFor_WalkingUpTheMap_ShowsBack()
    {
        Assert.AreEqual(FacingView.Back, WalkMath.ViewFor(new Vector2(0.2f, -1f), out _));
    }

    [Test]
    public void ViewFor_WalkingLeft_ShowsSideFlipped()
    {
        Assert.AreEqual(FacingView.Side, WalkMath.ViewFor(new Vector2(-1f, 0.3f), out bool flip));
        Assert.IsTrue(flip);
    }

    [Test]
    public void Turn_HalfWayThroughAHalfTurn_LooksSideways()
    {
        Vector2 mid = WalkMath.Turn(new Vector2(0f, 1f), new Vector2(0f, -1f), 0.5f);
        Assert.AreEqual(1f, Mathf.Abs(mid.x), 1e-4f);
        Assert.AreEqual(0f, mid.y, 1e-4f);
        Assert.AreEqual(FacingView.Side, WalkMath.ViewFor(mid, out _));
    }

    [Test]
    public void Turn_StartAndEnd_MatchTheTwoDirections()
    {
        Vector2 from = new Vector2(1f, 0f), to = new Vector2(0f, 1f);
        Vector2 start = WalkMath.Turn(from, to, 0f), end = WalkMath.Turn(from, to, 1f);
        Assert.AreEqual(from.x, start.x, 1e-4f);
        Assert.AreEqual(from.y, start.y, 1e-4f);
        Assert.AreEqual(to.x, end.x, 1e-4f);
        Assert.AreEqual(to.y, end.y, 1e-4f);
    }

    [Test]
    public void Turn_QuarterTurn_TakesTheShortWay()
    {
        // Right -> down: half way is diagonal right-down, not left-up.
        Vector2 mid = WalkMath.Turn(new Vector2(1f, 0f), new Vector2(0f, 1f), 0.5f);
        Assert.Greater(mid.x, 0f);
        Assert.Greater(mid.y, 0f);
    }

    [Test]
    public void Frame_StandingStill_IsTheIdleFrame()
    {
        Assert.AreEqual(0, WalkMath.Frame(false, 3.3f, 4f));
    }

    [Test]
    public void Frame_Walking_AlternatesBetweenTheTwoSteps()
    {
        Assert.AreEqual(1, WalkMath.Frame(true, 0.1f, 4f));
        Assert.AreEqual(2, WalkMath.Frame(true, 0.3f, 4f));
        Assert.AreEqual(1, WalkMath.Frame(true, 0.6f, 4f));
    }
}
