using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The map logic that works on the text layout alone: walkable cells, shortest path (BFS),
/// the wall shape and line of sight. Kept apart from Unity objects so it can be unit tested;
/// MapBuilder calls it with its own layout.
/// Rows[0] is the top of the map; '#' is a wall, every other character is floor.
/// Document coordinates: x to the right, y down.
/// </summary>
public static class GridMath
{
    /// <summary>Line of sight is checked at points this far apart (cells).</summary>
    const float SightStep = 0.05f;

    static readonly Vector2Int[] Directions =
        { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    public static bool InBounds(string[] rows, Vector2Int c) =>
        c.x >= 0 && c.y >= 0 && c.y < rows.Length && c.x < rows[c.y].Length;

    public static bool IsWalkable(string[] rows, Vector2Int c) => InBounds(rows, c) && rows[c.y][c.x] != '#';

    static bool IsWallCell(string[] rows, int x, int y) => InBounds(rows, new Vector2Int(x, y)) && rows[y][x] == '#';

    /// <summary>
    /// Shortest 4-direction path between two cells (breadth-first search).
    /// Includes both ends. Returns null when the target can't be reached.
    /// </summary>
    public static List<Vector2Int> FindPath(string[] rows, Vector2Int from, Vector2Int to) =>
        FindPath(rows, from, to, null);

    /// <summary>
    /// Shortest path that also avoids the cells <paramref name="blocked"/> says are closed.
    /// Its second argument is the number of steps from the start, so a door that opens
    /// later can be closed for an early arrival and open for a late one.
    /// </summary>
    public static List<Vector2Int> FindPath(string[] rows, Vector2Int from, Vector2Int to,
                                            System.Func<Vector2Int, int, bool> blocked)
    {
        if (!IsWalkable(rows, from) || !IsWalkable(rows, to)) return null;

        var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
        var steps = new Dictionary<Vector2Int, int> { [from] = 0 };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            if (cell == to) break;
            foreach (Vector2Int d in Directions)
            {
                Vector2Int next = cell + d;
                if (!IsWalkable(rows, next) || cameFrom.ContainsKey(next)) continue;
                if (blocked != null && blocked(next, steps[cell] + 1)) continue;
                cameFrom[next] = cell;
                steps[next] = steps[cell] + 1;
                queue.Enqueue(next);
            }
        }

        if (!cameFrom.ContainsKey(to)) return null;

        var path = new List<Vector2Int>();
        for (Vector2Int c = to; c != from; c = cameFrom[c]) path.Add(c);
        path.Add(from);
        path.Reverse();
        return path;
    }

    /// <summary>
    /// True when the point is inside a wall as it is drawn: a thin bar through the middle of
    /// the wall cells (or the full cell when thin walls are off). Points outside the map count as wall.
    /// </summary>
    public static bool IsWallAt(string[] rows, Vector2 p, bool thinWalls, float wallThickness)
    {
        var cell = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
        if (!InBounds(rows, cell)) return true;
        if (rows[cell.y][cell.x] != '#') return false;
        if (!thinWalls) return true;

        float h = wallThickness * Numbers.Half;
        Vector2 local = p - cell; // -0.5..0.5 inside the cell
        bool inX = Mathf.Abs(local.x) <= h, inY = Mathf.Abs(local.y) <= h;
        if (inX && inY) return true;                                                     // centre post
        if (inY && local.x >= 0 && IsWallCell(rows, cell.x + 1, cell.y)) return true;    // bar to the right
        if (inY && local.x <= 0 && IsWallCell(rows, cell.x - 1, cell.y)) return true;    // bar to the left
        if (inX && local.y >= 0 && IsWallCell(rows, cell.x, cell.y + 1)) return true;    // bar downward
        if (inX && local.y <= 0 && IsWallCell(rows, cell.x, cell.y - 1)) return true;    // bar upward
        return false;
    }

    /// <summary>
    /// True when nothing blocks the straight line between two positions.
    /// Uses the same wall shape that is drawn, so what the player sees is what counts.
    /// </summary>
    public static bool HasLineOfSight(string[] rows, Vector2 a, Vector2 b, bool thinWalls, float wallThickness)
    {
        float distance = Vector2.Distance(a, b);
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / SightStep));
        for (int i = 1; i < steps; i++)
            if (IsWallAt(rows, Vector2.Lerp(a, b, i / (float)steps), thinWalls, wallThickness)) return false;
        return true;
    }

    /// <summary>
    /// The point that is <paramref name="distance"/> cells along a path of neighbouring cells.
    /// Before the start it is the first cell, past the end it is the last one.
    /// </summary>
    public static Vector2 PointOnPath(List<Vector2Int> path, float distance)
    {
        if (path == null || path.Count == 0) return Vector2.zero;
        if (path.Count == 1) return path[0];
        float d = Mathf.Clamp(distance, 0f, path.Count - 1);
        int i = Mathf.Min((int)d, path.Count - 1 - 1);   // the start of the last segment
        return Vector2.Lerp(path[i], path[i + 1], d - i);
    }
}
