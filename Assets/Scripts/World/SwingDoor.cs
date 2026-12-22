using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A swinging door in a plain doorway. It never stops anyone, but while it is shut it blocks
/// sight: a guard or a camera can't see through it. It is open while someone (crew or guard)
/// stands in the doorway, so whether it is open is a pure function of run time, like every other
/// rule. The leaf itself moves by a little spring physics: whoever walks through pushes it open,
/// away from himself; once he is through, the spring swings it back, a little past closed, until
/// it settles. The doorways are found in the layout by the LevelSpawner.
/// </summary>
public class SwingDoor : MonoBehaviour
{
    const int SortingOrder = 3;                 // like the real doors: above the floor, below the crew
    const float LeafLength = 1f;                // cells
    const float LeafThickness = 0.11f;          // cells, the same thin black leaf as the real doors
    static readonly Color LeafColor = new Color(0.25f, 0.25f, 0.25f);   // dark grey: it doesn't stop anyone, unlike the black doors
    const float OpenAngle = 90f;
    const float ReachAcross = 0.9f;             // cells from the doorway where a body starts to push
    const float PushRange = 0.6f;               // cells a body walks while the door turns all the way
    const float ReachAlong = 0.7f;              // cells to the side: further away, the body is not in the doorway
    const float PushFollow = 30f;               // how fast the leaf follows a push (per second)
    const float Spring = 60f;                   // pull back to closed (per second squared, per degree)
    const float Damping = 5f;                   // per second: it swings past closed a little, then settles
    const float StillAngle = 0.5f;              // degrees: below this, with no speed, it is closed
    const float MaxStep = 0.02f;                // seconds: the spring is stepped finely, so a slow frame or fast time can't blow it up
    const float MaxAngle = 120f;                // degrees: the leaf never swings further than this

    /// <summary>The layout characters a doorway can be set in: walls and the other doors.</summary>
    const string WallLike = "#LSVZWGE";
    /// <summary>Layout characters of an empty doorway: plain floor, or 'D' for a doorway drawn on purpose.</summary>
    const string DoorwayChars = ".D";

    public Vector2Int Cell => cell;

    MapBuilder map;
    LevelSpawner spawner;
    Vector2Int cell;
    Vector2 along, across;                      // document directions: along the wall, through the doorway
    float cellSize;
    Vector2 spriteSize = Vector2.one;
    Transform leaf;
    float angle;                                // degrees; + swings toward +across
    float speed;                                // degrees per second

    public static SwingDoor Create(Transform parent, MapBuilder map, LevelSpawner spawner, Vector2Int cell, bool wallLeftAndRight)
    {
        var door = new GameObject($"Swing door ({cell.x},{cell.y})").AddComponent<SwingDoor>();
        door.transform.SetParent(parent, false);
        door.map = map;
        door.spawner = spawner;
        door.cell = cell;
        door.along = wallLeftAndRight ? Vector2.right : Vector2.up;
        door.across = wallLeftAndRight ? Vector2.up : Vector2.right;
        door.cellSize = Vector2.Distance(map.DocToWorld(Vector2.zero), map.DocToWorld(Vector2.right));

        var shape = new GameObject("Leaf").AddComponent<SpriteRenderer>();
        shape.transform.SetParent(door.transform, false);
        shape.sprite = map.WallLineSprite;     // a plain white square
        shape.color = LeafColor;
        shape.sortingOrder = SortingOrder;
        if (shape.sprite != null) door.spriteSize = shape.sprite.bounds.size;
        door.leaf = shape.transform;
        door.Place();
        return door;
    }

    /// <summary>
    /// The plain doorways of a layout: a floor cell in a wall, between two open areas.
    /// A cell inside a one-cell-wide corridor is not a doorway, and neither is a cell next to one.
    /// </summary>
    public static List<(Vector2Int cell, bool wallLeftAndRight)> FindDoorways(MapBuilder map)
    {
        var found = new List<(Vector2Int, bool)>();
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                if (DoorwayChars.IndexOf(map.CharAt(x, y)) < 0) continue;
                var c = new Vector2Int(x, y);
                if (IsDoorway(map, c, Vector2Int.right, Vector2Int.up)) found.Add((c, true));
                else if (IsDoorway(map, c, Vector2Int.up, Vector2Int.right)) found.Add((c, false));
            }
        return found;
    }

    static bool IsDoorway(MapBuilder map, Vector2Int c, Vector2Int wallDir, Vector2Int throughDir)
    {
        if (!IsWall(map, c - wallDir) || !IsWall(map, c + wallDir)) return false;
        Vector2Int before = c - throughDir, after = c + throughDir;
        if (!IsFloor(map, before) || !IsFloor(map, after)) return false;
        // Both sides open up: neither neighbour is itself squeezed between walls.
        return !Squeezed(map, before, wallDir) && !Squeezed(map, after, wallDir);
    }

    static bool Squeezed(MapBuilder map, Vector2Int c, Vector2Int wallDir) =>
        IsWall(map, c - wallDir) && IsWall(map, c + wallDir);

    static bool Inside(MapBuilder map, Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < map.Width && c.y < map.Height;
    static bool IsWall(MapBuilder map, Vector2Int c) => Inside(map, c) && WallLike.IndexOf(map.CharAt(c.x, c.y)) >= 0;
    static bool IsFloor(MapBuilder map, Vector2Int c) => Inside(map, c) && WallLike.IndexOf(map.CharAt(c.x, c.y)) < 0;

    void Update()
    {
        float dt = Time.deltaTime;
        float push = PushAngle();
        if (Mathf.Abs(push) > Mathf.Abs(angle) || (push != 0f && Mathf.Sign(push) != Mathf.Sign(angle)))
        {
            // Someone leans on the leaf: it moves with him.
            float before = angle;
            angle = Mathf.Lerp(angle, push, 1f - Mathf.Exp(-PushFollow * dt));
            speed = dt > 0f ? (angle - before) / dt : 0f;
        }
        else
        {
            // Nobody holds it: the spring swings it back.
            for (float left = dt; left > 0f; left -= MaxStep)
            {
                float step = Mathf.Min(MaxStep, left);
                speed += (-Spring * angle - Damping * speed) * step;
                angle += speed * step;
            }
            angle = Mathf.Clamp(angle, -MaxAngle, MaxAngle);
            if (Mathf.Abs(angle) < StillAngle && Mathf.Abs(speed) < StillAngle) angle = speed = 0f;
        }
        Place();
    }

    /// <summary>How far the bodies in the doorway hold the leaf open now: signed degrees, 0 = nobody.</summary>
    float PushAngle()
    {
        float best = 0f;
        if (spawner == null) return best;
        foreach (Character c in spawner.Characters) best = Stronger(best, PushBy(c.DocPos));
        foreach (Guard g in spawner.Guards) best = Stronger(best, PushBy(g.DocPos));
        return best;
    }

    /// <summary>Open at run time t: someone stands in the doorway. Shut, it blocks sight.</summary>
    public bool IsOpenAt(float t)
    {
        if (spawner == null) return true;
        foreach (Character c in spawner.Characters)
            if (InDoorway(c.RunPositionAt(t))) return true;
        foreach (Guard g in spawner.Guards)
            if (InDoorway(g.RunPositionAt(t))) return true;
        return false;
    }

    bool InDoorway(Vector2 body)
    {
        Vector2 offset = body - (Vector2)cell;
        return Mathf.Abs(Vector2.Dot(offset, along)) <= ReachAlong && Mathf.Abs(Vector2.Dot(offset, across)) < ReachAcross;
    }

    static float Stronger(float a, float b) => Mathf.Abs(b) > Mathf.Abs(a) ? b : a;

    float PushBy(Vector2 body)
    {
        Vector2 offset = body - (Vector2)cell;
        if (Mathf.Abs(Vector2.Dot(offset, along)) > ReachAlong) return 0f;
        float through = Vector2.Dot(offset, across);
        float amount = Mathf.Clamp01((ReachAcross - Mathf.Abs(through)) / PushRange);
        if (amount <= 0f) return 0f;
        // Before the doorway he pushes the leaf ahead of him; once through, the leaf is still open
        // on his side and rests against him until he walks on.
        float side = Mathf.Abs(angle) > StillAngle ? Mathf.Sign(angle) : -Mathf.Sign(through == 0f ? -1f : through);
        return side * OpenAngle * amount;
    }

    void Place()
    {
        Vector2 hinge = (Vector2)cell - along * (LeafLength * Numbers.Half);
        float rad = Mathf.Abs(angle) * Mathf.Deg2Rad;
        Vector2 side = angle >= 0f ? across : -across;
        Vector2 dir = along * Mathf.Cos(rad) + side * Mathf.Sin(rad);
        Vector3 worldHinge = map.DocToWorld(hinge);
        Vector3 worldDir = map.DocToWorld(hinge + dir) - worldHinge;
        leaf.SetPositionAndRotation(map.DocToWorld(hinge + dir * (LeafLength * Numbers.Half)),
                                    Quaternion.Euler(0f, 0f, Mathf.Atan2(worldDir.y, worldDir.x) * Mathf.Rad2Deg));
        leaf.localScale = new Vector3(cellSize * LeafLength / spriteSize.x, cellSize * LeafThickness / spriteSize.y, 1f);
    }
}
