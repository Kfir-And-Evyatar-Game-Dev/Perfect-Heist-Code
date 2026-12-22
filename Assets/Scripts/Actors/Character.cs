using System.Collections.Generic;
using UnityEngine;

public enum CharacterRole { Hacker, Burglar, Sneak, Impostor, Technician }

/// <summary>Setup data for one team member, edited in the LevelSpawner Inspector.</summary>
[System.Serializable]
public class CharacterData
{
    public string displayName = "Hacker";
    public CharacterRole role = CharacterRole.Hacker;
    [Tooltip("The character's image. Leave empty to keep the prefab's sprite.")]
    public Sprite sprite;
    [Tooltip("Tint applied to the sprite. Keep white for real images; use a colour for plain circles.")]
    public Color color = Color.white;
}

/// <summary>
/// A heist team member. Carries out its plan (a list of commands) as a pure
/// function of run time, so the same plan always gives the same result.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Character : MonoBehaviour
{
    const float MinMove = 1e-6f;                // squared; smaller moves count as standing still
    const int BodySortingOrder = 5;             // above the floor, cones and fixtures
    const float BoardedScale = 0.2f;            // size when it disappears into the van
    const float DiamondReach = 0.25f;           // cells

    /// <summary>Walking speed in cells per second (from the level design).</summary>
    [SerializeField, Min(0.01f)] float walkSpeed = 2f;
    public float Speed => walkSpeed;

    /// <summary>Seconds a character takes to get into the getaway van.</summary>
    [SerializeField, Min(0.01f)] float boardTime = 0.5f;
    public float BoardTime => boardTime;

    [Header("Sneak collision")]
    [SerializeField, Min(0.01f)] float controllerRadius = 0.15f;
    [SerializeField, Min(0.001f)] float controllerSkinWidth = 0.02f;
    [SerializeField, Min(0.001f)] float wallBlockTolerance = 0.01f;

    [SerializeField] SpriteRenderer body;

    /// <summary>The character's image (used by the planning screen for the portrait and path colour).</summary>
    public SpriteRenderer Body => body;

    public string DisplayName { get; private set; }
    public CharacterRole Role { get; private set; }
    public Vector2Int StartCell { get; private set; }
    public Vector2 DocPos { get; private set; }
    public bool HasDiamond { get; private set; }
    public bool InExit { get; set; }

    /// <summary>True once the character has climbed into the van and disappeared.</summary>
    public bool Boarded { get; private set; }

    public readonly List<Command> Plan = new List<Command>();

    /// <summary>The doors, terminals and guards the commands act on, and the level's rules.</summary>
    public HeistWorld World { get; private set; }

    MapBuilder map;
    Rigidbody2D rb;
    CharacterController controller;
    Collider2D col;
    Diamond touchingDiamond;
    ExitZone van;
    Color color;
    Vector3 baseScale;
    float boardStart = -1f;
    WalkAnimator walker;
    Vector2 facing = new Vector2(0f, 1f); // document coordinates (y down): facing the player
    Vector2 lastPos;
    float shownTime;     // the run time the character was last placed at
    ActionFx actionFx;

    // Running for the van after the alarm: from fleeStart along fleePath (fleeStart -1 = not fleeing).
    float fleeStart = -1f;
    Vector2 fleeFrom;
    List<Vector2Int> fleePath;
    float fleeLength;     // cells, from fleeFrom to the end of the path

    /// <summary>True once the alarm made this character drop the plan and run for the van.</summary>
    public bool Fleeing => fleeStart >= 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        col = GetComponent<Collider2D>();
        baseScale = transform.localScale;
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        walker = GetComponent<WalkAnimator>();
        if (walker == null) walker = gameObject.AddComponent<WalkAnimator>();
    }

    /// <summary>
    /// Turns the picture toward the way the character moved since the last frame, and
    /// steps while it moves. Works the same in the run and when scrubbing the timeline.
    /// </summary>
    void LateUpdate()
    {
        if (walker == null || !walker.HasFrames || Boarded) return;
        Vector2 moved = DocPos - lastPos;
        lastPos = DocPos;
        bool moving = moved.sqrMagnitude > MinMove;
        if (moving) facing = moved;

        // While doing something (a lock, a panel, a guard...), face what it is done to.
        bool panicking = Fleeing && shownTime >= fleeStart;
        Command doing = panicking ? null : CommandAt(shownTime);
        Vector2? target = doing?.LookAt(shownTime);
        if (!moving && target is Vector2 at && (at - DocPos).sqrMagnitude > MinMove) facing = at - DocPos;
        if (actionFx != null)
        {
            actionFx.Show(doing, shownTime, DocPos, target, body == null || body.enabled);
            actionFx.ShowPanic(panicking, shownTime - fleeStart, DocPos);
        }
        walker.Show(facing, moving, Time.time);
    }

    public void Init(MapBuilder map, CharacterData data, Vector2Int startCell, HeistWorld world = null)
    {
        this.map = map;
        World = world;
        DisplayName = data.displayName;
        Role = data.role;
        if (Role == CharacterRole.Sneak)
        {
            // A CharacterController is a 3D collider, and Unity won't put 3D and 2D colliders on the
            // same object (this one has a CircleCollider2D for the triggers), so it lives on a child.
            var body3D = new GameObject("CharacterController3D");
            body3D.transform.SetParent(transform, false);
            controller = body3D.AddComponent<CharacterController>();
            controller.radius = controllerRadius;
            controller.height = Numbers.Twice * controllerRadius;   // a sphere-tall capsule
            controller.skinWidth = controllerSkinWidth;
            controller.stepOffset = 0f;
            controller.minMoveDistance = 0f;
            controller.enabled = false;
        }
        StartCell = startCell;
        color = data.color;
        name = data.displayName;
        if (body != null)
        {
            if (data.sprite != null) body.sprite = data.sprite;
            body.color = color;
            body.sortingOrder = BodySortingOrder;
        }
        CharacterInfo info = CharacterCatalog.Get(Role);
        if (walker != null && info != null) walker.Setup(body, info.portrait);
        if (actionFx == null)
        {
            actionFx = gameObject.AddComponent<ActionFx>();
            actionFx.Init(map, body);
        }
        ResetState();
        lastPos = DocPos;
    }

    /// <summary>
    /// Lays the commands out one after another on the timeline. Use PlanLayout.PrepareAll
    /// to lay out the whole crew, so doors opened by one character count for the others.
    /// </summary>
    public bool PreparePlan()
    {
        float t = 0f;
        Vector2Int cell = StartCell;
        foreach (Command c in Plan) c.Prepared = false;
        foreach (Command c in Plan)
        {
            c.Prepared = c.Prepare(this, map, t, cell);
            if (!c.Prepared)
            {
                Debug.LogWarning($"{DisplayName}: can't do \"{c.Label}\" from ({cell.x},{cell.y}).", this);
                return false;
            }
            t = c.EndTime;
            cell = c.EndCell;
        }
        return true;
    }

    public float PlanEndTime => Plan.Count == 0 ? 0f : Plan[Plan.Count - 1].EndTime;

    /// <summary>When the character is done in this run: the end of the plan, or of the run to the van.</summary>
    public float RunEndTime => Fleeing ? fleeStart + fleeLength / walkSpeed : PlanEndTime;

    /// <summary>
    /// The alarm went off at time t: drop whatever is being done and run the shortest way to
    /// the van at <paramref name="vanCell"/>. The heist is loud now, so a shut door on the way
    /// is kicked open without stopping; only a vent is still too narrow for all but the Sneak.
    /// With no way out the character stays where it is.
    /// </summary>
    public void Flee(float t, Vector2Int vanCell)
    {
        if (Boarded || boardStart >= 0f || Fleeing) return;
        fleeStart = t;
        fleeFrom = DocPos;
        var from = new Vector2Int(Mathf.RoundToInt(DocPos.x), Mathf.RoundToInt(DocPos.y));
        fleePath = map.FindPath(from, vanCell, (cell, steps) => World != null && World.BlocksFleeing(cell, Role));
        fleeLength = fleePath == null ? 0f : Vector2.Distance(fleeFrom, fleePath[0]) + fleePath.Count - 1;
        if (fleePath == null || World == null) return;

        // Break the shut doors on the way, at the moment the character reaches each one.
        float toPath = Vector2.Distance(fleeFrom, fleePath[0]);
        for (int i = 0; i < fleePath.Count; i++)
        {
            Door door = World.DoorAt(fleePath[i]);
            if (door == null || !door.CanBeBroken) continue;
            float reach = t + Mathf.Max(0f, toPath + i - HalfCell) / walkSpeed;
            if (!door.IsOpenAt(reach)) door.BreakAt(reach);
        }
    }

    const float HalfCell = 0.5f;             // a door is reached at the edge of its cell

    /// <summary>Where the character is at run time t: on the plan, or on the way to the van.</summary>
    public Vector2 RunPositionAt(float t)
    {
        if (!Fleeing || t < fleeStart) return PositionAt(t);
        if (fleePath == null) return fleeFrom;
        float distance = (t - fleeStart) * walkSpeed;
        float toPath = Vector2.Distance(fleeFrom, fleePath[0]);
        if (distance < toPath) return Vector2.Lerp(fleeFrom, fleePath[0], distance / toPath);
        return GridMath.PointOnPath(fleePath, distance - toPath);
    }

    /// <summary>Document position at a given run time.</summary>
    public Vector2 PositionAt(float t)
    {
        foreach (Command c in Plan)
        {
            if (t < c.StartTime) return c.StartCell;
            if (t < c.EndTime) return c.PositionAt(t - c.StartTime);
        }
        return Plan.Count == 0 ? (Vector2)StartCell : Plan[Plan.Count - 1].EndCell;
    }

    /// <summary>The command being carried out at run time t, or null between and after them.</summary>
    public Command CommandAt(float t)
    {
        foreach (Command c in Plan)
            if (c.Prepared && t >= c.StartTime && t < c.EndTime) return c;
        return null;
    }

    /// <summary>During the run: start due commands and move with physics so triggers fire.</summary>
    public bool Simulate(float t)
    {
        shownTime = t;
        if (Boarded) return true;

        Vector2 plannedPosition = RunPositionAt(t);
        Vector3 target = map.DocToWorld(plannedPosition);
        if (controller != null && boardStart < 0f)
        {
            controller.enabled = true;
            Physics.SyncTransforms(); // the child follows this object; let the controller see where it is now
            CollisionFlags hits = controller.Move(target - controller.transform.position);

            // Bring this object (sprite, 2D trigger collider) to where the controller ended up.
            Vector3 moved = controller.transform.position;
            controller.transform.localPosition = Vector3.zero;
            transform.position = moved;
            DocPos = map.WorldToDocPosition(transform.position);
            if ((hits & CollisionFlags.Sides) != 0 &&
                (target - transform.position).sqrMagnitude > wallBlockTolerance * wallBlockTolerance)
                return false;
        }
        else
        {
            DocPos = plannedPosition;
        }
        foreach (Command c in Plan)
        {
            if (!c.Begun && !Fleeing && t >= c.StartTime)
            {
                c.Begun = true;
                c.Begin(this);
            }
        }

        // Plan (or the run to the van) finished while touching the van: start climbing in.
        if (boardStart < 0f && van != null && InExit && t >= RunEndTime)
            boardStart = t;

        if (controller != null && boardStart < 0f) return true;
        if (boardStart >= 0f)
        {
            if (controller != null) controller.enabled = false;
            // Slide into the van and shrink over BoardTime seconds, then disappear.
            float p = Mathf.Clamp01((t - boardStart) / BoardTime);
            target = Vector3.Lerp(target, van.transform.position, p);
            transform.localScale = baseScale * Mathf.Lerp(1f, BoardedScale, p);
            if (p >= 1f)
            {
                Boarded = true;
                if (actionFx != null) actionFx.ShowPanic(false, 0f, DocPos);
                if (body != null) body.enabled = false;
                col.enabled = false; // no more camera or exit collisions
                return true;
            }
        }
        rb.MovePosition(target);
        return true;
    }

    /// <summary>During planning: show where the character will be at time t.</summary>
    public void ShowAt(float t)
    {
        shownTime = t;
        DocPos = PositionAt(t);
        transform.position = map.DocToWorld(DocPos);
    }

    public void ResetState()
    {
        if (controller != null) controller.enabled = false;
        HasDiamond = false;
        InExit = false;
        Boarded = false;
        boardStart = -1f;
        fleeStart = -1f;
        fleePath = null;
        if (actionFx != null) actionFx.ShowPanic(false, 0f, DocPos);
        touchingDiamond = null;
        van = null;
        foreach (Command c in Plan) c.Begun = false;
        transform.localScale = baseScale;
        if (col != null) col.enabled = true;
        if (body != null)
        {
            body.enabled = true;
            body.color = color;
        }
        if (map != null) ShowAt(0f);
    }

    public void MarkDetected()
    {
        if (body != null) body.color = Color.red;
    }

    public void TryPickup()
    {
        // The trigger may not have fired yet in this physics step, so also ask
        // the physics engine directly which colliders overlap our position.
        if (touchingDiamond == null)
        {
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(map.DocToWorld(DocPos), DiamondReach))
                if (hit.TryGetComponent(out Diamond d)) touchingDiamond = d;
        }

        if (touchingDiamond != null && !touchingDiamond.Collected)
        {
            touchingDiamond.Collect(this);
            HasDiamond = true;
        }
        else
        {
            Debug.Log($"{DisplayName} tried to pick up, but isn't standing on the diamond.", this);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Diamond d)) touchingDiamond = d;
        if (other.TryGetComponent(out ExitZone e))
        {
            InExit = true;
            van = e;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out Diamond d) && d == touchingDiamond) touchingDiamond = null;
        if (other.TryGetComponent(out ExitZone _)) InExit = false;
    }
}
