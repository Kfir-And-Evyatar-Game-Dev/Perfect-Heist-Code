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
    MapBuilder map;
    HeistWorld world;
    SpriteRenderer shape;

    // A real door (lock, service, gate, exit) is a leaf on a hinge at one side of the doorway.
    // When it opens, the one who opens it pushes it, and it turns 90 degrees away from him.
    const float LeafLength = 1f;                // cells: the whole doorway
    const float LeafThickness = 0.11f;          // cells: a thin black leaf, clear on any floor
    static readonly Color LeafColor = Color.black;
    // The exit door is a one-way swinging door: grey like the swinging doors, it only swings
    // outward, and only while someone inside pushes it (once it is unlocked, when the diamond is taken).
    static readonly Color ExitLeafColor = new Color(0.25f, 0.25f, 0.25f);
    const float ExitReachAlong = 0.7f;          // cells to the side: further away, the body is not in the doorway
    Vector2 outward;                            // document direction out of the building, for the exit door
    const float SwingSeconds = 0.9f;            // nobody walks through: it still swings open by itself
    const float PushStart = 0.9f;               // cells before the doorway where the push starts
    const float PushRange = 0.6f;               // cells the pusher walks while the door turns
    const float OpenAngle = 90f;

    // Kicked open while running from the alarm: the leaf slams past the wall, bounces and shakes,
    // splinters of wood fly out, a burst marks the kick, and a cloud of dust spreads and settles.
    const float SlamSeconds = 0.08f, SlamOvershoot = 30f, BounceDamping = 7f, BounceSpeed = 32f;
    const float SlamShake = 0.12f, SlamShakeSeconds = 0.4f;
    const int SplinterCount = 18, BackSplinters = 4;      // a few fly back toward the kicker
    const float SplinterSeconds = 0.9f, SplinterMinSpeed = 1.5f, SplinterMaxSpeed = 4.5f, SplinterSpread = 75f;
    const float SplinterMinSize = 0.05f, SplinterMaxSize = 0.17f, SplinterStretch = 3f, SplinterSpin = 900f;
    const float FadeFrom = 0.6f;                // part of a piece's life before it starts to fade
    const float BackSplinterSpeed = 0.5f;       // splinters flying back are this much slower
    const float SplinterSlowdown = 0.5f;        // part of its speed a splinter loses by the end of its life
    const float FullTurn = Numbers.FullTurnDegrees;
    const float SlamShakeFreqX = 90f, SlamShakeFreqY = 70f;   // different, so the shake is not a straight line
    const float ShakeFreqRatioY = 1.3f;         // the same for the rattle of a lock being picked
    const float MinWorkSeconds = 0.01f;         // never divide by a zero-length work
    const float DustMinOut = 0.4f;              // even the slowest puff drifts out of the doorway this much
    const float DustMinSize = 0.7f, DustSizeRange = 0.6f;    // puff sizes vary between 0.7 and 1.3 times
    const float DustMaxTurn = 90f, DustSpin = 40f;
    const int BurstPieces = 2;                  // two squares at 45 degrees make a star
    const float BurstTurn = 45f, BurstSpin = 30f, BurstStartPhase = 0.3f;

    // Each random property of a piece uses its own salt, so they don't move together.
    const int SpreadSalt = 1, SpeedSalt = 2, StartSalt = 3, SpinSalt = 4, TurnSalt = 5, SizeSalt = 6;
    const int DustSideSalt = 7, DustOutSalt = 8, DustTurnSalt = 9, DustSizeSalt = 10;

    // Noise: the usual sin-hash (fract(sin(x) * big)), deterministic for the same inputs.
    const float NoiseA = 12.9898f, NoiseB = 78.233f, NoiseScale = 43758.5453f;

    // Draw order: dust above the leaf, splinters above the dust, the star on top.
    const int DustLayer = SortingOrder + 1, SplinterLayer = SortingOrder + 2, BurstLayer = SortingOrder + 3;
    static readonly Color[] SplinterColors =
    {
        new Color(0.08f, 0.08f, 0.08f), new Color(0.35f, 0.2f, 0.08f), new Color(0.55f, 0.35f, 0.15f), new Color(0.2f, 0.12f, 0.05f),
    };
    const int DustCount = 6;
    const float DustSeconds = 1.1f, DustStartSize = 0.25f, DustEndSize = 0.9f, DustDrift = 0.7f, DustAlpha = 0.55f;
    static readonly Color DustColor = new Color(0.75f, 0.72f, 0.66f);
    const float BurstSeconds = 0.18f, BurstSize = 1.3f;
    static readonly Color BurstColor = new Color(1f, 0.92f, 0.4f);

    Transform leaf;
    Vector2 along, across;                      // document directions: along the wall, through the doorway
    float cellSize;
    Vector2 spriteSize = Vector2.one;
    readonly List<float> breaks = new List<float>();
    SpriteRenderer[] splinters, dust, burst;

    /// <summary>Real doors can be kicked open by a crew member running from the alarm; lasers and vents can't.</summary>
    public bool CanBeBroken => Hinged(Kind);

    static bool Hinged(DoorKind kind) =>
        kind == DoorKind.Lock || kind == DoorKind.Service || kind == DoorKind.DualGate || kind == DoorKind.Exit;

    public void Init(MapBuilder map, Vector2Int cell, DoorKind kind, RunClock clock, HeistWorld world)
    {
        Cell = cell;
        Kind = kind;
        this.clock = clock;
        this.map = map;
        this.world = world;
        name = $"{kind} ({cell.x},{cell.y})";
        transform.position = map.DocToWorld(cell);

        GameObject holder = gameObject;
        if (Hinged(kind))
        {
            holder = new GameObject("Leaf");
            holder.transform.SetParent(transform, false);
            leaf = holder.transform;
            cellSize = Vector2.Distance(map.DocToWorld(Vector2.zero), map.DocToWorld(Vector2.right));
            bool wallLeftAndRight = IsWall(cell.x - 1, cell.y) && IsWall(cell.x + 1, cell.y);
            along = wallLeftAndRight ? Vector2.right : Vector2.up;
            across = wallLeftAndRight ? Vector2.up : Vector2.right;
        }
        shape = holder.AddComponent<SpriteRenderer>();
        shape.sprite = map.WallLineSprite; // a plain white square
        shape.color = leaf == null ? ColorOf(kind) : kind == DoorKind.Exit ? ExitLeafColor : LeafColor;
        if (leaf != null)
        {
            // Out of the building is the side nearer to the edge of the map (the street).
            Vector2Int a = cell + Vector2Int.RoundToInt(across), b = cell - Vector2Int.RoundToInt(across);
            outward = EdgeDistance(a) <= EdgeDistance(b) ? across : -across;
        }
        shape.sortingOrder = SortingOrder;
        if (shape.sprite != null) spriteSize = shape.sprite.bounds.size;
        if (leaf == null) transform.localScale = new Vector3(Size / spriteSize.x, Size / spriteSize.y, 1f);
        else MakeSplinters();
    }

    int EdgeDistance(Vector2Int c) => Mathf.Min(Mathf.Min(c.x, c.y), Mathf.Min(map.Width - 1 - c.x, map.Height - 1 - c.y));

    /// <summary>How far the bodies in the doorway push the exit door open now (0..1).</summary>
    float ExitPush(float t)
    {
        float best = 0f;
        if (world == null) return best;
        foreach (Character c in world.Crew) best = Mathf.Max(best, PushOf(c.RunPositionAt(t)));
        foreach (Guard g in world.Guards) best = Mathf.Max(best, PushOf(g.RunPositionAt(t)));
        return best;
    }

    float PushOf(Vector2 body)
    {
        Vector2 offset = body - (Vector2)Cell;
        if (Mathf.Abs(Vector2.Dot(offset, along)) > ExitReachAlong) return 0f;
        return Mathf.Clamp01((PushStart - Mathf.Abs(Vector2.Dot(offset, across))) / PushRange);
    }

    bool IsWall(int x, int y) => x < 0 || y < 0 || x >= map.Width || y >= map.Height || map.CharAt(x, y) == '#';

    /// <summary>A fixed pseudo-random number in [0, 1) for piece i, so every replay looks the same.</summary>
    static float Noise(int i, int salt) => Mathf.Repeat(Mathf.Sin(i * NoiseA + salt * NoiseB) * NoiseScale, 1f);

    SpriteRenderer[] MakePieces(string title, int count, int order)
    {
        var pieces = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var piece = new GameObject(title).AddComponent<SpriteRenderer>();
            piece.transform.SetParent(transform, false);
            piece.sprite = map.WallLineSprite;
            piece.sortingOrder = order;
            piece.enabled = false;
            pieces[i] = piece;
        }
        return pieces;
    }

    void MakeSplinters()
    {
        splinters = MakePieces("Splinter", SplinterCount, SplinterLayer);
        dust = MakePieces("Dust", DustCount, DustLayer);
        burst = MakePieces("Burst", BurstPieces, BurstLayer);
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
        breaks.Clear();
    }

    /// <summary>Kicked open for good at time t by someone running for the van.</summary>
    public void BreakAt(float t)
    {
        OpenAt(t);
        breaks.Add(t);
    }

    public void AddWork(float from, float until) => works.Add(new Vector2(from, until));

    /// <summary>How far the work on the door has got at time t (0..1), or -1 when nobody works on it.</summary>
    float WorkProgress(float t)
    {
        foreach (Vector2 w in works)
            if (t >= w.x && t < w.y) return (t - w.x) / Mathf.Max(MinWorkSeconds, w.y - w.x);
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

    /// <summary>When the opening that is on at time t started, or -1 when the door is shut then.</summary>
    float OpenedAt(float t)
    {
        float from = -1f;
        foreach (Vector2 o in openings)
            if (t >= o.x && t < o.y && (from < 0f || o.x < from)) from = o.x;
        return from;
    }

    /// <summary>The crew member nearest the door at time t: the one who pushes it.</summary>
    Character PusherAt(float t)
    {
        Character best = null;
        float bestDistance = float.PositiveInfinity;
        if (world != null)
            foreach (Character c in world.Crew)
            {
                float d = Vector2.Distance(c.RunPositionAt(t), Cell);
                if (d < bestDistance) { bestDistance = d; best = c; }
            }
        return best;
    }

    void UpdateLeaf(float t)
    {
        float from = OpenedAt(t);
        float angle = 0f;
        Vector2 away = across;
        Vector2 shake = Vector2.zero;
        bool broken = false;
        if (from >= 0f)
        {
            Character pusher = PusherAt(from);
            if (pusher != null && Vector2.Dot(pusher.RunPositionAt(from) - (Vector2)Cell, across) > 0f) away = -across;
            float since = t - from;
            broken = breaks.Contains(from);
            if (broken)
            {
                angle = since < SlamSeconds
                    ? (OpenAngle + SlamOvershoot) * since / SlamSeconds
                    : OpenAngle + SlamOvershoot * Mathf.Exp(-(since - SlamSeconds) * BounceDamping) * Mathf.Cos((since - SlamSeconds) * BounceSpeed);
                if (since < SlamShakeSeconds)
                    shake = new Vector2(Mathf.Sin(since * SlamShakeFreqX), Mathf.Cos(since * SlamShakeFreqY)) * SlamShake * (1f - since / SlamShakeSeconds);
            }
            else
            {
                float timed = Mathf.SmoothStep(0f, 1f, since / SwingSeconds);
                float pushed = 0f;
                if (pusher != null)
                    pushed = Mathf.Clamp01((Vector2.Dot(pusher.RunPositionAt(t) - (Vector2)Cell, away) + PushStart) / PushRange);
                angle = OpenAngle * Mathf.Max(timed, pushed);
            }
        }
        else
        {
            float work = WorkProgress(t);   // a lock being picked rattles
            if (work >= 0f) shake = new Vector2(Mathf.Sin(t * ShakeSpeed), Mathf.Cos(t * ShakeSpeed * ShakeFreqRatioY)) * ShakeSize;
        }

        if (Kind == DoorKind.Exit && from >= 0f && !broken)
        {
            away = outward;
            angle = OpenAngle * ExitPush(t);
        }

        // The hinge is on one side of the doorway; the leaf turns from along the wall to across it.
        Vector2 hinge = (Vector2)Cell - along * (LeafLength * Numbers.Half);
        float rad = angle * Mathf.Deg2Rad;
        Vector2 dir = along * Mathf.Cos(rad) + away * Mathf.Sin(rad);
        Vector3 worldHinge = map.DocToWorld(hinge);
        Vector3 worldDir = map.DocToWorld(hinge + dir) - worldHinge;
        leaf.SetPositionAndRotation(map.DocToWorld(hinge + dir * (LeafLength * Numbers.Half)) + (Vector3)(shake * cellSize),
                                    Quaternion.Euler(0f, 0f, Mathf.Atan2(worldDir.y, worldDir.x) * Mathf.Rad2Deg));
        leaf.localScale = new Vector3(cellSize * LeafLength / spriteSize.x, cellSize * LeafThickness / spriteSize.y, 1f);

        UpdateSplinters(broken ? t - from : -1f, away);
    }

    Vector3 PieceScale(float sizeX, float sizeY) =>
        new Vector3(cellSize * sizeX / spriteSize.x, cellSize * sizeY / spriteSize.y, 1f);

    void UpdateSplinters(float since, Vector2 away)
    {
        // Splinters: most fly on through the doorway, a few back toward the kicker. They slow down,
        // spin, and fade at the end.
        for (int i = 0; i < splinters.Length; i++)
        {
            SpriteRenderer piece = splinters[i];
            bool show = since >= 0f && since < SplinterSeconds;
            piece.enabled = show;
            if (!show) continue;
            float k = since / SplinterSeconds;
            Vector2 forward = i < BackSplinters ? -away : away;
            float spread = Numbers.Signed(Noise(i, SpreadSalt)) * SplinterSpread * Mathf.Deg2Rad;
            Vector2 dir = forward * Mathf.Cos(spread) + along * Mathf.Sin(spread);
            float speed = Mathf.Lerp(SplinterMinSpeed, SplinterMaxSpeed, Noise(i, SpeedSalt)) * (i < BackSplinters ? BackSplinterSpeed : 1f);
            float travelled = speed * since * (1f - k * SplinterSlowdown);
            Vector2 start = (Vector2)Cell + along * (Noise(i, StartSalt) - Numbers.Half) * LeafLength;
            piece.transform.position = map.DocToWorld(start + dir * travelled);
            float spin = SplinterSpin * Numbers.Signed(Noise(i, SpinSalt));
            piece.transform.rotation = Quaternion.Euler(0f, 0f, Noise(i, TurnSalt) * FullTurn + spin * since);
            float size = Mathf.Lerp(SplinterMinSize, SplinterMaxSize, Noise(i, SizeSalt));
            piece.transform.localScale = PieceScale(size * SplinterStretch, size);
            Color c = SplinterColors[i % SplinterColors.Length];
            c.a = k < FadeFrom ? 1f : 1f - (k - FadeFrom) / (1f - FadeFrom);
            piece.color = c;
        }

        // Dust: soft grey squares that grow, drift out of the doorway and fade.
        for (int i = 0; i < dust.Length; i++)
        {
            SpriteRenderer puff = dust[i];
            bool show = since >= 0f && since < DustSeconds;
            puff.enabled = show;
            if (!show) continue;
            float k = since / DustSeconds;
            float side = Numbers.Signed(Noise(i, DustSideSalt));
            Vector2 drift = (away * (DustMinOut + Noise(i, DustOutSalt)) + along * side) * DustDrift * Mathf.Sqrt(k);
            puff.transform.position = map.DocToWorld((Vector2)Cell + drift);
            puff.transform.rotation = Quaternion.Euler(0f, 0f, Noise(i, DustTurnSalt) * DustMaxTurn + k * DustSpin * side);
            float size = Mathf.Lerp(DustStartSize, DustEndSize, Mathf.Sqrt(k)) * (DustMinSize + DustSizeRange * Noise(i, DustSizeSalt));
            puff.transform.localScale = PieceScale(size, size);
            puff.color = new Color(DustColor.r, DustColor.g, DustColor.b, DustAlpha * (1f - k) * (1f - k));
        }

        // The kick: a bright star that pops at the doorway and is gone in a moment.
        for (int i = 0; i < burst.Length; i++)
        {
            SpriteRenderer star = burst[i];
            bool show = since >= 0f && since < BurstSeconds;
            star.enabled = show;
            if (!show) continue;
            float k = since / BurstSeconds;
            star.transform.position = map.DocToWorld(Cell);
            star.transform.rotation = Quaternion.Euler(0f, 0f, i * BurstTurn + k * BurstSpin);
            float size = BurstSize * Mathf.Sin(k * Mathf.PI * Numbers.Half + BurstStartPhase);
            star.transform.localScale = PieceScale(size, size);
            star.color = new Color(BurstColor.r, BurstColor.g, BurstColor.b, 1f - k);
        }
    }

    void Update()
    {
        if (shape == null || clock == null || Kind == DoorKind.Vent) return;
        float t = clock.CurrentTime;
        if (leaf != null)
        {
            UpdateLeaf(t);
            return;
        }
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
            position += new Vector3(Mathf.Sin(t * ShakeSpeed), Mathf.Cos(t * ShakeSpeed * ShakeFreqRatioY), 0f) * ShakeSize;
        }
        transform.SetPositionAndRotation(position, turn);
        transform.localScale = scale;
    }

    Vector3 basePosition, baseScale;
}
