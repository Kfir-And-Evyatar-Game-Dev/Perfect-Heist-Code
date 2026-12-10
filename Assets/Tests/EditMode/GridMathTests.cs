using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Unit tests for the map logic: shortest path (BFS), walls and line of sight (GridMath).</summary>
public class GridMathTests
{
    // A small room with one pillar in the middle, at (2,2). Row 0 is the top.
    static readonly string[] Room =
    {
        "#####",
        "#...#",
        "#.#.#",
        "#...#",
        "#####",
    };

    const float Thickness = 0.25f;

    [Test]
    public void FindPath_StraightLine_GoesCellByCell()
    {
        List<Vector2Int> path = GridMath.FindPath(Room, new Vector2Int(1, 1), new Vector2Int(3, 1));
        CollectionAssert.AreEqual(new[] { new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(3, 1) }, path);
    }

    [Test]
    public void FindPath_AroundThePillar_IsShortestAndValid()
    {
        var from = new Vector2Int(1, 2);
        var to = new Vector2Int(3, 2);
        List<Vector2Int> path = GridMath.FindPath(Room, from, to);

        Assert.AreEqual(5, path.Count); // 4 steps around the pillar, never through it
        Assert.AreEqual(from, path[0]);
        Assert.AreEqual(to, path[path.Count - 1]);
        for (int i = 1; i < path.Count; i++)
        {
            Assert.AreEqual(1, Mathf.Abs(path[i].x - path[i - 1].x) + Mathf.Abs(path[i].y - path[i - 1].y), "each step is one cell");
            Assert.IsTrue(GridMath.IsWalkable(Room, path[i]), "never walks into a wall");
        }
    }

    [Test]
    public void FindPath_SameCell_IsJustThatCell()
    {
        var cell = new Vector2Int(3, 3);
        CollectionAssert.AreEqual(new[] { cell }, GridMath.FindPath(Room, cell, cell));
    }

    [Test]
    public void FindPath_ClosedOffRoom_ReturnsNull()
    {
        string[] split =
        {
            "#####",
            "#.#.#",
            "#####",
        };
        Assert.IsNull(GridMath.FindPath(split, new Vector2Int(1, 1), new Vector2Int(3, 1)));
    }

    [Test]
    public void FindPath_IntoAWallOrOffTheMap_ReturnsNull()
    {
        Assert.IsNull(GridMath.FindPath(Room, new Vector2Int(1, 1), new Vector2Int(2, 2)));
        Assert.IsNull(GridMath.FindPath(Room, new Vector2Int(1, 1), new Vector2Int(9, 9)));
    }

    [Test]
    public void FindPath_ClosedDoor_GoesTheOtherWayAround()
    {
        var door = new Vector2Int(2, 1); // the short way from (1,1) to (3,1) along the top row
        List<Vector2Int> path = GridMath.FindPath(Room, new Vector2Int(1, 1), new Vector2Int(3, 1), (cell, steps) => cell == door);

        Assert.IsNotNull(path);
        CollectionAssert.DoesNotContain(path, door);
        Assert.AreEqual(7, path.Count); // around the pillar: down, across the bottom, up
    }

    [Test]
    public void FindPath_DoorThatOpensInTime_IsUsed()
    {
        // The door is shut for the first step only; the walker reaches it on step 1, so it's
        // shut then. When it opens from step 1 on, the short way is used.
        var door = new Vector2Int(2, 1);
        var from = new Vector2Int(1, 1);
        var to = new Vector2Int(3, 1);
        Assert.AreEqual(7, GridMath.FindPath(Room, from, to, (cell, steps) => cell == door && steps < 2).Count);
        Assert.AreEqual(3, GridMath.FindPath(Room, from, to, (cell, steps) => cell == door && steps < 1).Count);
    }

    [Test]
    public void IsWallAt_ThinWalls_OnlyTheBarIsSolid()
    {
        // The pillar is a lone wall cell: only its small centre post blocks.
        Assert.IsTrue(GridMath.IsWallAt(Room, new Vector2(2f, 2f), true, Thickness));
        Assert.IsFalse(GridMath.IsWallAt(Room, new Vector2(2.3f, 2.3f), true, Thickness));
        // With thin walls off the whole cell blocks.
        Assert.IsTrue(GridMath.IsWallAt(Room, new Vector2(2.3f, 2.3f), false, Thickness));
    }

    [Test]
    public void IsWallAt_BarJoiningTwoWallCells_IsSolid()
    {
        // Top wall: the bar runs from (1,0) toward its neighbour (2,0).
        Assert.IsTrue(GridMath.IsWallAt(Room, new Vector2(1.4f, 0f), true, Thickness));
        Assert.IsTrue(GridMath.IsWallAt(Room, new Vector2(-1f, 2f), true, Thickness), "outside the map counts as wall");
    }

    [Test]
    public void HasLineOfSight_OpenRow_CanSee()
    {
        Assert.IsTrue(GridMath.HasLineOfSight(Room, new Vector2(1f, 1f), new Vector2(3f, 1f), true, Thickness));
    }

    [Test]
    public void HasLineOfSight_ThroughThePillar_IsBlocked()
    {
        Assert.IsFalse(GridMath.HasLineOfSight(Room, new Vector2(1f, 2f), new Vector2(3f, 2f), true, Thickness));
    }

    [Test]
    public void HasLineOfSight_PastTheThinPillar_CanSee()
    {
        // A line that passes the pillar cell off-centre misses the thin post.
        Assert.IsTrue(GridMath.HasLineOfSight(Room, new Vector2(1f, 2.35f), new Vector2(3f, 2.35f), true, Thickness));
    }

    [Test]
    public void PointOnPath_HalfwayBetweenCells_IsInTheMiddle()
    {
        var path = new List<Vector2Int> { new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(2, 2) };
        Assert.AreEqual(new Vector2(2f, 1.5f), GridMath.PointOnPath(path, 1.5f));
    }

    [Test]
    public void PointOnPath_BeforeStartAndPastEnd_StaysOnTheEnds()
    {
        var path = new List<Vector2Int> { new Vector2Int(1, 1), new Vector2Int(2, 1) };
        Assert.AreEqual(new Vector2(1f, 1f), GridMath.PointOnPath(path, -3f));
        Assert.AreEqual(new Vector2(2f, 1f), GridMath.PointOnPath(path, 10f));
    }
}
