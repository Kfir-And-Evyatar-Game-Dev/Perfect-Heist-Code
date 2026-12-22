using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A guard walking back and forth between two cells on a fixed schedule, optionally
/// stopping at a storage cell on the way. At every change of direction it stops and
/// turns around slowly, and its view cone turns with it.
/// Sees characters inside a cone in front of it, but not through walls.
/// After an alarm it freezes for a moment, then leaves its patrol and runs to the last place
/// where someone was seen. Every new sighting sends it to the new place (it follows, never cuts off).
/// </summary>
public class Guard : MonoBehaviour
{
    const float MinPeriod = 0.1f;               // seconds, so a zero period never divides by zero
    const float TurnAngle = 1f;                 // degrees; smaller changes of direction are not a turn
    const float TurnShareOfWalk = 0.5f;         // turning may take at most half the walking time
    const float NoDirection = 0.0001f;
    const float ChaseLookAhead = 0.1f;          // cells; the running guard faces this far ahead
    static readonly Color GizmoColor = new Color(1f, 0.6f, 0f, 0.8f);

    [Tooltip("How far the guard sees, in cells.")]
    [SerializeField] float viewDistance = 3f;

    [Tooltip("Total width of the view cone, in degrees.")]
    [SerializeField] float viewAngle = 90f;

    [Tooltip("Seconds the guard takes to turn around at the end of a walk. Taken out of the walking time, so the patrol period stays the same.")]
    [SerializeField, Min(0f)] float turnSeconds = 1f;

    [Tooltip("Optional child object that is rotated to face the walking direction (only for guards without walk frames).")]
    [SerializeField] Transform facingVisual;

    [Tooltip("Tick if the image shows the guard looking toward the bottom of the picture.")]
    [SerializeField] bool imageFacesDown = true;

    [Tooltip("Name of the walk frames in Resources/Walk (see WalkAnimator).")]
    [SerializeField] string spriteSet = "Guard";

    public Vector2 DocPos { get; private set; }
    /// <summary>Walking direction in document coordinates (y down).</summary>
    public Vector2 Facing { get; private set; } = Vector2.up;

    MapBuilder map;
    Vector2Int pointA, pointB;
    GuardRoute route;
    WalkAnimator walker;
    bool walking;

    /// <summary>The level's doors: a running guard goes around the ones that are shut. Given by the LevelSpawner.</summary>
    public HeistWorld World { get; set; }

    public Vector2Int PatrolStart => pointA;
    public Vector2Int PatrolEnd => pointB;
    public Vector2Int? StorageStop => route.visitStorage ? route.storageCell : null;

    [Tooltip("Colour of the guard's field of view.")]
    [SerializeField] Color viewColor = new Color(0.1f, 0.4f, 1f, 0.42f);

    /// <summary>One piece of the patrol: walk a leg, stand still, or turn on the spot.</summary>
    struct Segment
    {
        public Vector2 from, to;          // positions (equal when standing or turning)
        public Vector2 faceFrom, faceTo;  // facing at the start and the end
        public float duration;
        public bool walk;
    }

    readonly List<Segment> schedule = new List<Segment>();

    // Alarm: the guard froze at frozenAt (alarmStart -1 = no alarm). From chaseStart he runs at
    // chaseSpeed from chaseFrom onto chasePath, which ends at the last place where someone was seen.
    float alarmStart = -1f;
    float chaseStart;
    float chaseSpeed;
    Vector2 frozenAt;
    Vector2 chaseFrom;
    List<Vector2Int> chasePath;

    public bool Alarmed => alarmStart >= 0f;

    /// <summary>
    /// The Impostor keeps the guard talking. He stops walking when she comes up to him
    /// (stopFrom), waits for her looking at her, talks from start for seconds, then walks on.
    /// </summary>
    struct Distraction
    {
        public float start, seconds;
        public float stopFrom;        // he stops and turns to her (she called him over)
        public float noticeFrom;      // from here on the guard doesn't report her: she is walking up to talk
        public Character by;
        public object source;         // the command that made it
    }

    readonly List<Distraction> distractions = new List<Distraction>();

    public void ClearDistractions() => distractions.Clear();

    /// <summary>
    /// From <paramref name="stopFrom"/> the guard stands still and looks at <paramref name="by"/>; from
    /// <paramref name="start"/> they talk for <paramref name="seconds"/>, and then he goes on with his patrol.
    /// </summary>
    /// <remarks><paramref name="approachStart"/>: when she starts walking up to him. He doesn't report her from then on.</remarks>
    public void AddDistraction(float start, float seconds, Character by, float stopFrom, float approachStart, object source) =>
        distractions.Add(new Distraction
        {
            start = start,
            seconds = seconds,
            by = by,
            stopFrom = Mathf.Min(stopFrom, start),
            noticeFrom = Mathf.Min(approachStart, start),
            source = source,
        });

    /// <summary>
    /// True from the moment this character starts walking up to the guard to talk: he doesn't
    /// report her then, nor after the talk (he has met her and thinks she belongs here),
    /// so she can walk away when he turns back to his patrol. Everyone else he still reports.
    /// </summary>
    public bool IsDistractedBy(Character c, float t) =>
        !Alarmed && distractions.Exists(d => d.by == c && t >= d.noticeFrom);

    /// <summary>True while the guard is talking to the Impostor: he is busy with her and sees no one at all.</summary>
    public bool IsTalking(float t) => !Alarmed && DistractionAt(t).HasValue;

    Distraction? DistractionAt(float t)
    {
        foreach (Distraction d in distractions)
            if (t >= d.start && t < d.start + d.seconds) return d;
        return null;
    }

    /// <summary>The distraction during which the guard stands still at time t (waiting for her or talking).</summary>
    Distraction? StopAt(float t)
    {
        foreach (Distraction d in distractions)
            if (t >= d.stopFrom && t < d.start + d.seconds) return d;
        return null;
    }

    /// <summary>
    /// The patrol is paused while the guard waits for her and talks, then goes on from where he
    /// stopped. Stops made by <paramref name="ignore"/> (a command) are left out.
    /// </summary>
    float PatrolTime(float t, object ignore = null)
    {
        float patrol = t;
        foreach (Distraction d in distractions)
            if (ignore == null || d.source != ignore)
                patrol -= Mathf.Clamp(t - d.stopFrom, 0f, d.start + d.seconds - d.stopFrom);
        return patrol;
    }

    public string DistractionsKey()
    {
        var sb = new System.Text.StringBuilder();
        foreach (Distraction d in distractions) sb.Append(d.start.ToString("0.000")).Append('+').Append(d.seconds.ToString("0.000")).Append('/').Append(d.stopFrom.ToString("0.000")).Append(';');
        return sb.ToString();
    }

    /// <summary>
    /// Called by the RunClock when the alarm goes off at time t: the guard stops where he is
    /// for <paramref name="reactionSeconds"/>, then runs the shortest way (around walls) to the
    /// cell where someone was seen, around the doors that are shut.
    /// </summary>
    public void RaiseAlarm(float t, Vector2Int seenAt, float speed, float reactionSeconds)
    {
        ShowAt(t);
        frozenAt = DocPos;
        alarmStart = t;
        chaseSpeed = speed;
        StartChase(t + reactionSeconds, frozenAt, seenAt);
    }

    /// <summary>
    /// Someone was seen again at <paramref name="seenAt"/> during the alarm: the guard heads there
    /// from where he is now. He still waits out his first moment of surprise.
    /// </summary>
    public void ChaseTo(float t, Vector2Int seenAt)
    {
        if (ChaseTarget == null || ChaseTarget == seenAt) return;
        ShowAt(t);
        StartChase(Mathf.Max(t, chaseStart), DocPos, seenAt);
    }

    void StartChase(float start, Vector2 from, Vector2Int to)
    {
        var fromCell = new Vector2Int(Mathf.RoundToInt(from.x), Mathf.RoundToInt(from.y));
        List<Vector2Int> path = map.FindPath(fromCell, to, (cell, steps) =>
            World != null && World.BlocksGuard(cell, start + steps / chaseSpeed));
        if (path == null) return; // no way there (shut doors): he stays where he is, or keeps going to the old place
        chasePath = path;
        chaseFrom = from;
        chaseStart = start;
    }

    /// <summary>Back to the plain patrol, for a new attempt.</summary>
    public void ClearAlarm()
    {
        alarmStart = -1f;
        chasePath = null;
    }

    /// <summary>The place the guard is running to during an alarm (null without an alarm).</summary>
    public Vector2Int? ChaseTarget => Alarmed && chasePath != null ? chasePath[chasePath.Count - 1] : null;

    public void Init(MapBuilder map, Vector2Int start, GuardRoute route)
    {
        this.map = map;
        pointA = start;
        pointB = route.patrolEnd;
        this.route = route;
        Facing = route.stationaryFacing.normalized;
        BuildSchedule();

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        walker = GetComponent<WalkAnimator>();
        if (walker == null) walker = gameObject.AddComponent<WalkAnimator>();
        walker.Setup(sr, spriteSet);
        ShowAt(0f);

        // Blue field of view that follows the guard, turns with him and stops at walls.
        if (sr != null)
        {
            VisionCone cone = VisionCone.Create(name + " view", map, () => DocPos, () => Facing,
                                                viewDistance, viewAngle, viewColor, sr.sharedMaterial, VisionCone.SortingOrder);
            cone.ClosedDoors = () => World?.ClosedDoorsNow();
            cone.transform.SetParent(transform.parent, true);
        }
    }

    /// <summary>
    /// Lays out one patrol loop: A -> B (-> storage, wait, -> B) -> A, with a turn on the
    /// spot wherever the direction changes. Waiting and turning time come out of the
    /// walking time, so one loop always takes route.period seconds.
    /// </summary>
    void BuildSchedule()
    {
        schedule.Clear();
        var points = new List<Vector2> { pointA, pointB };
        if (route.visitStorage)
        {
            points.Add(route.storageCell);
            points.Add(pointB);
        }
        points.Add(pointA);

        // Walking legs, skipping the ones with no length (e.g. a guard that stands still).
        var legs = new List<(Vector2 from, Vector2 to)>();
        for (int i = 0; i + 1 < points.Count; i++)
            if (points[i] != points[i + 1]) legs.Add((points[i], points[i + 1]));

        float period = Mathf.Max(MinPeriod, route.period);
        if (legs.Count == 0) return; // stands still: see ShowAt

        float dwell = route.visitStorage ? Mathf.Clamp(route.storageDwell, 0f, period - MinPeriod) : 0f;
        int turns = 0;
        for (int i = 0; i < legs.Count; i++)
            if (Vector2.Angle(Dir(legs[i]), Dir(legs[(i + 1) % legs.Count])) > TurnAngle) turns++;
        float turn = Mathf.Min(turnSeconds, (period - dwell) * TurnShareOfWalk / Mathf.Max(1, turns));
        float walkTime = period - dwell - turn * turns;

        float total = 0f;
        foreach (var leg in legs) total += Vector2.Distance(leg.from, leg.to);

        for (int i = 0; i < legs.Count; i++)
        {
            var leg = legs[i];
            Vector2 dir = Dir(leg), next = Dir(legs[(i + 1) % legs.Count]);
            schedule.Add(new Segment
            {
                from = leg.from,
                to = leg.to,
                faceFrom = dir,
                faceTo = dir,
                walk = true,
                duration = walkTime * Vector2.Distance(leg.from, leg.to) / total,
            });
            if (route.visitStorage && leg.to == (Vector2)route.storageCell && dwell > 0f)
                schedule.Add(new Segment { from = leg.to, to = leg.to, faceFrom = dir, faceTo = dir, duration = dwell });
            if (Vector2.Angle(dir, next) > TurnAngle)
                schedule.Add(new Segment { from = leg.to, to = leg.to, faceFrom = dir, faceTo = next, duration = turn });
        }
    }

    static Vector2 Dir((Vector2 from, Vector2 to) leg) => (leg.to - leg.from).normalized;

    /// <summary>Patrol position and facing at run time t (the same t always gives the same pose).</summary>
    public void ShowAt(float t)
    {
        if (map == null) return;

        walking = false;
        if (Alarmed && t >= alarmStart)
        {
            ChaseAt(t);
        }
        else
        {
            PatrolPose(PatrolTime(t), out Vector2 pos, out Vector2 facing, out walking);
            DocPos = pos;
            Facing = facing;
            if (StopAt(t) is Distraction d)
            {
                Vector2 toHer = d.by.PositionAt(t) - pos;
                if (toHer.sqrMagnitude > NoDirection) Facing = toHer.normalized;
                walking = false;
            }
        }

        transform.position = map.DocToWorld(DocPos);
        if (walker != null && walker.HasFrames)
        {
            walker.Show(Facing, walking, t);
        }
        else if (facingVisual != null)
        {
            var worldFacing = new Vector3(Facing.x, -Facing.y, 0f); // document y points down
            facingVisual.up = imageFacesDown ? -worldFacing : worldFacing;
        }
    }

    /// <summary>Where the guard is at run time t on his patrol (without moving him; no alarm).</summary>
    public Vector2 PositionAt(float t) => PositionAt(t, null);

    /// <summary>Like PositionAt(t), leaving out the stops made by <paramref name="ignore"/> (a command).</summary>
    public Vector2 PositionAt(float t, object ignore)
    {
        PatrolPose(PatrolTime(t, ignore), out Vector2 pos, out _, out _);
        return pos;
    }

    void PatrolPose(float patrolTime, out Vector2 pos, out Vector2 facing, out bool isWalking)
    {
        isWalking = false;
        if (schedule.Count == 0)
        {
            pos = pointA;
            facing = route.stationaryFacing.normalized;
            return;
        }
        float phase = Mathf.Repeat(patrolTime, Mathf.Max(MinPeriod, route.period));
        Segment s = schedule[schedule.Count - 1];
        foreach (Segment seg in schedule)
        {
            s = seg;
            if (phase < seg.duration) break;
            phase -= seg.duration;
        }
        float p = s.duration > 0f ? Mathf.Clamp01(phase / s.duration) : 1f;
        pos = Vector2.Lerp(s.from, s.to, p);
        facing = WalkMath.Turn(s.faceFrom, s.faceTo, p);
        isWalking = s.walk;
    }

    /// <summary>
    /// The alarm: frozen on the spot until chaseStart, then running from chaseFrom to the first
    /// cell of the path (he may have been between cells) and along it.
    /// </summary>
    void ChaseAt(float t)
    {
        if (chasePath == null || t < chaseStart)
        {
            DocPos = chasePath == null ? frozenAt : chaseFrom;
            return;
        }
        float distance = (t - chaseStart) * chaseSpeed;
        DocPos = PointOnChase(distance);
        Vector2 ahead = PointOnChase(distance + ChaseLookAhead) - DocPos;
        if (ahead.sqrMagnitude > NoDirection) Facing = ahead.normalized;
        walking = distance < Vector2.Distance(chaseFrom, chasePath[0]) + chasePath.Count - 1;
    }

    /// <summary>Where the guard is at run time t: on his patrol, or frozen or running after the alarm.</summary>
    public Vector2 RunPositionAt(float t)
    {
        if (!Alarmed || t < alarmStart) return PositionAt(t);
        if (chasePath == null || t < chaseStart) return chasePath == null ? frozenAt : chaseFrom;
        return PointOnChase((t - chaseStart) * chaseSpeed);
    }

    Vector2 PointOnChase(float distance)
    {
        float toPath = Vector2.Distance(chaseFrom, chasePath[0]);
        if (distance < toPath) return Vector2.Lerp(chaseFrom, chasePath[0], distance / toPath);
        return GridMath.PointOnPath(chasePath, distance - toPath);
    }

    public bool CanSee(Vector2 target)
    {
        Vector2 toTarget = target - DocPos;
        if (toTarget.magnitude > viewDistance) return false;
        if (toTarget.sqrMagnitude > NoDirection && Vector2.Angle(Facing, toTarget) > viewAngle * Numbers.Half) return false;
        return map.HasLineOfSight(DocPos, target);
    }

    void OnDrawGizmos()
    {
        // Draws the view cone in the Scene view.
        Gizmos.color = GizmoColor;
        Vector3 forward = new Vector3(Facing.x, -Facing.y, 0f);
        Vector3 left = Quaternion.Euler(0, 0, viewAngle * Numbers.Half) * forward * viewDistance;
        Vector3 right = Quaternion.Euler(0, 0, -viewAngle * Numbers.Half) * forward * viewDistance;
        Vector3 p = transform.position;
        Gizmos.DrawLine(p, p + left);
        Gizmos.DrawLine(p, p + right);
        Gizmos.DrawLine(p + left, p + right);
    }
}
