using System.Collections.Generic;
using UnityEngine;

/// <summary>Draws route previews and selection markers on the planning map.</summary>
internal sealed class PlanningMapPreview
{
    // Sizes in map cells, times in seconds.
    const float PulseBase = 0.18f, PulseRange = 0.12f, PulseSpeed = 5f;
    const float CameraMarkerExtraAlpha = 0.2f;
    static readonly Color CameraMarkerColor = new Color(1f, 0.2f, 0.2f);
    const int PathSortingOrder = 4, MarkerSortingOrder = 1;
    const int PathCapVertices = 4, PathCornerVertices = 2;   // rounded ends and corners
    const float SelectedPathAlpha = 0.95f, OtherPathAlpha = 0.45f;
    const float SelectedPathWidth = 0.1f, OtherPathWidth = 0.06f;
    const float PathStep = 0.1f;                // seconds between two points of a path
    const float TimeTolerance = 0.001f;         // so the last point is not lost to rounding
    const int MinPathPoints = 2;
    const float PatrolDotSpacing = 0.3f, PatrolDotSize = 0.12f;
    static readonly Color PatrolDotColor = new Color(0.3f, 0.55f, 1f, 0.8f);
    const float CellMarkerSize = 0.86f, CameraMarkerSize = 1f;

    readonly Transform root;
    readonly MapBuilder map;
    readonly LevelSpawner spawner;
    readonly Dictionary<Character, LineRenderer> paths = new Dictionary<Character, LineRenderer>();
    readonly List<SpriteRenderer> cellMarkers = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> cameraMarkers = new List<SpriteRenderer>();

    public PlanningMapPreview(Transform parent, MapBuilder map, LevelSpawner spawner)
    {
        root = parent;
        this.map = map;
        this.spawner = spawner;
        foreach (Character character in spawner.Characters) CreatePath(character);
        CreateGuardRoutes();
        CreateCellMarkers();
        CreateTargetMarkers();
    }

    public void SetMode(PlanMode mode)
    {
        foreach (SpriteRenderer marker in cellMarkers) marker.enabled = mode == PlanMode.ChooseCell;
        foreach (SpriteRenderer marker in cameraMarkers) marker.enabled = mode == PlanMode.ChooseCamera;
        foreach (var pair in targetMarkers)
            foreach (SpriteRenderer marker in pair.Value) marker.enabled = mode == pair.Key;
    }

    public void UpdateHighlights(float time)
    {
        float pulse = PulseBase + PulseRange * Mathf.Sin(time * PulseSpeed);
        foreach (SpriteRenderer marker in cellMarkers) marker.color = new Color(1f, 1f, 1f, pulse);
        var targetColor = new Color(CameraMarkerColor.r, CameraMarkerColor.g, CameraMarkerColor.b, pulse + CameraMarkerExtraAlpha);
        foreach (SpriteRenderer marker in cameraMarkers) marker.color = targetColor;
        foreach (var pair in targetMarkers)
            foreach (SpriteRenderer marker in pair.Value) marker.color = targetColor;
    }

    /// <summary>Highlights on the doors and terminals ("Open/Use") and on the lasers ("Laser off").</summary>
    readonly Dictionary<PlanMode, List<SpriteRenderer>> targetMarkers = new Dictionary<PlanMode, List<SpriteRenderer>>
    {
        [PlanMode.ChooseDoor] = new List<SpriteRenderer>(),
        [PlanMode.ChooseLaser] = new List<SpriteRenderer>(),
        [PlanMode.ChoosePanel] = new List<SpriteRenderer>(),
    };

    void CreateTargetMarkers()
    {
        HeistWorld world = spawner.World;
        if (world == null) return;
        foreach (Door d in world.Doors)
        {
            if (d.Kind == DoorKind.Lock || d.Kind == DoorKind.Service || d.Kind == DoorKind.Grate)
                targetMarkers[PlanMode.ChooseDoor].Add(NewMarker("Door marker", map.DocToWorld(d.Cell), CameraMarkerSize));
            if (d.Kind == DoorKind.Laser)
                targetMarkers[PlanMode.ChooseLaser].Add(NewMarker("Laser marker", map.DocToWorld(d.Cell), CameraMarkerSize));
        }
        foreach (Vector2Int t in world.Terminals)
            targetMarkers[PlanMode.ChooseDoor].Add(NewMarker("Terminal marker", map.DocToWorld(t), CameraMarkerSize));
        foreach (Vector2Int p in world.Panels)
            targetMarkers[PlanMode.ChoosePanel].Add(NewMarker("Panel marker", map.DocToWorld(p), CameraMarkerSize));
    }

    void CreatePath(Character c)
    {
        var lr = new GameObject("Path " + c.DisplayName).AddComponent<LineRenderer>();
        lr.transform.SetParent(root, false);
        lr.useWorldSpace = true;
        lr.sortingOrder = PathSortingOrder;
        lr.numCapVertices = PathCapVertices;
        lr.numCornerVertices = PathCornerVertices;
        if (c.Body != null) lr.sharedMaterial = c.Body.sharedMaterial; // a sprite material that is always in the build
        paths[c] = lr;
    }

    public void RefreshPaths(Character selected)
    {
        foreach (var pair in paths)
        {
            Character c = pair.Key;
            LineRenderer lr = pair.Value;
            if (c == null || lr == null) continue;

            Color col = PlanningUI.RoleColor(c.Role);
            col.a = c == selected ? SelectedPathAlpha : OtherPathAlpha;
            lr.startColor = lr.endColor = col;
            lr.widthMultiplier = c == selected ? SelectedPathWidth : OtherPathWidth;

            var points = new List<Vector3>();
            float end = c.PlanEndTime;
            for (float t = 0f; t <= end + TimeTolerance; t += PathStep) points.Add(map.DocToWorld(c.PositionAt(t)));
            if (points.Count < MinPathPoints) points.Clear();
            lr.positionCount = points.Count;
            lr.SetPositions(points.ToArray());
        }
    }

    /// <summary>Dotted line along every guard's patrol, so the player sees where the guard walks.</summary>
    void CreateGuardRoutes()
    {
        foreach (Guard g in spawner.Guards)
        {
            DrawPatrolLeg(g.PatrolStart, g.PatrolEnd);
            if (g.StorageStop.HasValue) DrawPatrolLeg(g.PatrolEnd, g.StorageStop.Value);
        }
    }

    void DrawPatrolLeg(Vector2 a, Vector2 b)
    {
        int dots = Mathf.CeilToInt(Vector2.Distance(a, b) / PatrolDotSpacing);
        for (int i = 0; i < dots; i++)
        {
            SpriteRenderer dot = NewMarker("Patrol dot", map.DocToWorld(Vector2.Lerp(a, b, i / (float)dots)), PatrolDotSize);
            dot.color = PatrolDotColor;
            dot.enabled = true;
        }
    }

    /// <summary>Highlights shown while choosing where to walk or which camera to switch off.</summary>
    void CreateCellMarkers()
    {
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (map.IsWalkable(new Vector2Int(x, y)))
                    cellMarkers.Add(NewMarker("Cell marker", map.DocToWorld(new Vector2(x, y)), CellMarkerSize));

        foreach (SecurityCamera cam in spawner.Cameras)
            cameraMarkers.Add(NewMarker("Camera marker", cam.transform.position, CameraMarkerSize));
    }

    SpriteRenderer NewMarker(string name, Vector3 position, float size)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(root, false);
        sr.transform.position = position;
        sr.sprite = map.WallLineSprite; // any plain white square
        sr.sortingOrder = MarkerSortingOrder;
        Vector2 s = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        sr.transform.localScale = new Vector3(size / s.x, size / s.y, 1f);
        sr.enabled = false;
        return sr;
    }

}

