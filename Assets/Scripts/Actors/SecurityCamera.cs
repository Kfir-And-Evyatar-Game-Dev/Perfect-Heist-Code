using UnityEngine;

/// <summary>
/// A security camera that sees every character inside its radius (not through walls).
/// Detection uses a trigger collider, so it relies on 2D physics collisions.
/// The hacker can switch it off for a few seconds.
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public class SecurityCamera : MonoBehaviour
{
    const float AllAround = 360f;

    [Tooltip("Child sprite (a circle) that shows the viewing radius.")]
    [SerializeField] SpriteRenderer rangeRenderer;
    [SerializeField] Color activeColor = new Color(1f, 0.08f, 0.05f, 0.42f);
    [SerializeField] Color disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.2f);

    public Vector2Int Cell { get; private set; }
    public float Radius { get; private set; }

    MapBuilder map;
    RunClock clock;
    float disabledUntil = -1f;
    VisionCone cone;

    public void Init(MapBuilder map, Vector2Int cell, float radius, RunClock clock)
    {
        this.map = map;
        this.clock = clock;
        Cell = cell;
        Radius = radius;

        var col = GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = radius;

        // The view is drawn as rays that stop at walls, instead of a plain circle.
        if (rangeRenderer != null)
        {
            Material mat = rangeRenderer.sharedMaterial;
            rangeRenderer.enabled = false;
            cone = VisionCone.Create("Camera view", map, () => Cell, null, radius, AllAround, activeColor, mat, VisionCone.SortingOrder);
            cone.ClosedDoors = () => clock != null && clock.World != null ? clock.World.ClosedDoorsNow() : null;
            cone.transform.SetParent(transform.parent, true);
        }

        ResetState();
    }

    /// <summary>
    /// Switched off at time t: in the run, since the Hacker's command began; while planning,
    /// by any planned "Cam off" (so scrubbing the timeline shows it).
    /// </summary>
    public bool IsDisabledAt(float t)
    {
        if (t < disabledUntil) return true;
        if (clock == null || clock.State != RunState.Planning) return false;
        foreach (Vector2 off in plannedOff)
            if (t >= off.x && t < off.y) return true;
        return false;
    }

    readonly System.Collections.Generic.List<Vector2> plannedOff = new System.Collections.Generic.List<Vector2>();

    public void ClearPlannedOff() => plannedOff.Clear();

    public void PlanOff(float from, float seconds) => plannedOff.Add(new Vector2(from, from + seconds));

    public void DisableFor(float seconds) => disabledUntil = clock.RunTime + seconds;

    public void ResetState() => disabledUntil = -1f;

    void Update()
    {
        if (cone != null && clock != null)
            cone.SetColor(IsDisabledAt(clock.CurrentTime) ? disabledColor : activeColor);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.TryGetComponent(out Character c)) return;

        if (clock == null || clock.State != RunState.Running) return;
        if (IsDisabledAt(clock.RunTime)) return;

        // The collider has the character's own radius added; check the exact design radius.
        // A cell exactly on the edge of the circle is outside it (the level design counts on that).
        if (Vector2.Distance(Cell, c.DocPos) >= Radius) return;
        if (!map.HasLineOfSight(Cell, c.DocPos)) return;
        if (clock.World != null && clock.World.DoorBlocksSight(Cell, c.DocPos, clock.RunTime)) return;

        clock.ReportDetected(c, "the camera");
    }
}
