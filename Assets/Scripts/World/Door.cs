using System.Collections.Generic;
using UnityEngine;

/// <summary>What stands in a door cell of the layout, and who can get through it.</summary>
public enum DoorKind
{
    /// <summary>'L': a locked door. Anyone can pick the lock; the Burglar is much faster.</summary>
    Lock,
    /// <summary>'S': a service door. Only the Technician can open it.</summary>
    Service,
    /// <summary>'V': a narrow vent. Only the Sneak fits through; it never needs opening.</summary>
    Vent,
    /// <summary>'Z': a laser barrier. Crossing it while it is on sets off the alarm.</summary>
    Laser,
    /// <summary>'W': a double gate. It opens when two crew members stand on its two plates ('p') within a second.</summary>
    DualGate,
    /// <summary>'G': a grate over a vent. The Technician unscrews it; then, like a vent, only the Sneak fits.</summary>
    Grate,
    /// <summary>'E': an exit door that opens only from inside: it unlocks once the diamond is taken.</summary>
    Exit,
}

/// <summary>
/// A door, vent or laser on one map cell. Whether it is open is a pure function of run
/// time: the plan says when someone opens it, so the planning preview and the run agree.
/// The openings are written by the crew's commands (PlanLayout) before every run.
/// </summary>
public class Door : MonoBehaviour
{
    const float Forever = float.PositiveInfinity;
    const int SortingOrder = 3;                 // above the floor and fixtures, below the crew
    const float Size = 0.9f;                    // part of a cell
    static readonly Color LockColor = new Color(0.55f, 0.32f, 0.12f, 0.75f);
    static readonly Color ServiceColor = new Color(0.25f, 0.55f, 0.65f, 0.75f);
    static readonly Color VentColor = new Color(0.45f, 0.45f, 0.5f, 0.45f);
    static readonly Color LaserColor = new Color(1f, 0.1f, 0.1f, 0.55f);
    static readonly Color GateColor = new Color(0.35f, 0.3f, 0.25f, 0.8f);
    static readonly Color GrateColor = new Color(0.3f, 0.32f, 0.36f, 0.8f);
    static readonly Color ExitColor = new Color(0.2f, 0.5f, 0.25f, 0.6f);

    public DoorKind Kind { get; private set; }
    public Vector2Int Cell { get; private set; }

    /// <summary>Times when the door is open: [from, until).</summary>
    readonly List<Vector2> openings = new List<Vector2>();

    RunClock clock;
    SpriteRenderer shape;

    public void Init(MapBuilder map, Vector2Int cell, DoorKind kind, RunClock clock)
    {
        Cell = cell;
        Kind = kind;
        this.clock = clock;
        name = $"{kind} ({cell.x},{cell.y})";
        transform.position = map.DocToWorld(cell);

        shape = gameObject.AddComponent<SpriteRenderer>();
        shape.sprite = map.WallLineSprite; // a plain white square
        shape.color = ColorOf(kind);
        shape.sortingOrder = SortingOrder;
        Vector2 s = shape.sprite != null ? (Vector2)shape.sprite.bounds.size : Vector2.one;
        transform.localScale = new Vector3(Size / s.x, Size / s.y, 1f);
    }

    static Color ColorOf(DoorKind kind)
    {
        switch (kind)
        {
            case DoorKind.Service: return ServiceColor;
            case DoorKind.Vent: return VentColor;
            case DoorKind.Laser: return LaserColor;
            case DoorKind.DualGate: return GateColor;
            case DoorKind.Grate: return GrateColor;
            case DoorKind.Exit: return ExitColor;
            default: return LockColor;
        }
    }

    public string Title
    {
        get
        {
            switch (Kind)
            {
                case DoorKind.Service: return "service door";
                case DoorKind.Vent: return "vent";
                case DoorKind.Laser: return "laser";
                case DoorKind.DualGate: return "double gate";
                case DoorKind.Grate: return "grate";
                case DoorKind.Exit: return "exit door (it opens from inside once the diamond is taken)";
                default: return "locked door";
            }
        }
    }

    /// <summary>Times when someone works on the door (picks the lock, unscrews the grate): [from, until).</summary>
    readonly List<Vector2> works = new List<Vector2>();

    public void ClearOpenings()
    {
        openings.Clear();
        works.Clear();
    }

    public void AddWork(float from, float until) => works.Add(new Vector2(from, until));

    /// <summary>How far the work on the door has got at time t (0..1), or -1 when nobody works on it.</summary>
    float WorkProgress(float t)
    {
        foreach (Vector2 w in works)
            if (t >= w.x && t < w.y) return (t - w.x) / Mathf.Max(0.01f, w.y - w.x);
        return -1f;
    }

    /// <summary>Open from <paramref name="from"/> for <paramref name="seconds"/> (or for good).</summary>
    public void OpenAt(float from, float seconds = Forever) => openings.Add(new Vector2(from, from + seconds));

    /// <summary>The first time at or after t when the door is open, or infinity when nobody opens it.</summary>
    public float NextOpening(float t)
    {
        if (IsOpenAt(t)) return t;
        float next = Forever;
        foreach (Vector2 o in openings)
            if (o.x > t && o.x < next) next = o.x;
        return next;
    }

    public bool IsOpenAt(float t)
    {
        if (Kind == DoorKind.Vent) return true;
        foreach (Vector2 o in openings)
            if (t >= o.x && t < o.y) return true;
        return false;
    }

    /// <summary>True when this character can't be in the cell at time t.</summary>
    public bool Blocks(CharacterRole role, float t)
    {
        if (Kind == DoorKind.Vent) return role != CharacterRole.Sneak;
        if (Kind == DoorKind.Grate) return role != CharacterRole.Sneak || !IsOpenAt(t);
        return !IsOpenAt(t);
    }

    /// <summary>A short summary of the openings, to see when the plan stops changing them.</summary>
    public string OpeningsKey()
    {
        var sb = new System.Text.StringBuilder();
        foreach (Vector2 o in openings) sb.Append(o.x.ToString("0.000")).Append('-').Append(o.y.ToString("0.000")).Append(';');
        return sb.ToString();
    }

    const float ShakeSize = 0.03f, ShakeSpeed = 40f;     // a lock being picked rattles
    const float GrateEndScale = 0.35f, GrateTurn = 25f;  // a grate being unscrewed shrinks and turns away

    void Update()
    {
        if (shape == null || clock == null || Kind == DoorKind.Vent) return;
        float t = clock.CurrentTime;
        shape.enabled = !IsOpenAt(t);
        if (baseScale == Vector3.zero)
        {
            basePosition = transform.position;
            baseScale = transform.localScale;
        }

        float work = WorkProgress(t);
        Vector3 position = basePosition;
        Vector3 scale = baseScale;
        Quaternion turn = Quaternion.identity;
        if (work >= 0f && Kind == DoorKind.Grate)
        {
            scale = baseScale * Mathf.Lerp(1f, GrateEndScale, work);
            turn = Quaternion.Euler(0f, 0f, GrateTurn * work);
        }
        else if (work >= 0f)
        {
            position += new Vector3(Mathf.Sin(t * ShakeSpeed), Mathf.Cos(t * ShakeSpeed * 1.3f), 0f) * ShakeSize;
        }
        transform.SetPositionAndRotation(position, turn);
        transform.localScale = scale;
    }

    Vector3 basePosition, baseScale;
}
