using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Builds the floor and walls of a level from a text layout,
/// using the same grid notation as the level design document.
/// Row 0 of the layout is the TOP of the map (y grows downward in the document),
/// while Unity's Y grows upward, so rows are flipped when placing tiles.
/// </summary>
public class MapBuilder : MonoBehaviour
{
    [Header("Tilemaps")]
    [SerializeField] Tilemap floorTilemap;
    [SerializeField] Tilemap wallsTilemap;

    [Header("Tiles")]
    [SerializeField] TileBase floorTile;
    [SerializeField] TileBase wallTile;

    [Header("Layout ('#' = wall, everything else = floor)")]
    [TextArea(8, 20)]
    [SerializeField]
    string layout =
        "###########\n" +
        "#...&#1.$.#\n" +
        "#....D....#\n" +
        "#....#....#\n" +
        "#....#....#\n" +
        "##D#####D##\n" +
        "..P......X.";

    [Tooltip("Move the Main Camera to the middle of the map after building.")]
    [SerializeField] bool centerCamera = true;

    [Header("Thin walls (looks only: a wall cell still blocks movement and sight)")]
    [Tooltip("Draw walls as thin lines through the middle of the wall cells instead of full tiles.")]
    [SerializeField] bool thinWalls = true;
    [SerializeField, Range(0.05f, 1f)] float wallThickness = 0.25f;
    [Tooltip("Any plain white square sprite, e.g. Sprites/Wall.")]
    [SerializeField] Sprite wallLineSprite;

    /// <summary>A plain white square sprite, also used for markers on the map.</summary>
    public Sprite WallLineSprite => wallLineSprite;
    [SerializeField] Color wallColor = new Color(0.22f, 0.25f, 0.32f);

    [Header("Floor tiles (in Play only)")]
    [Tooltip("Width of the grout line between floor tiles, as a part of one cell. 0 = plain floor.")]
    [SerializeField, Range(0f, 0.3f)] float groutWidth = 0.06f;

    [Tooltip("Grout colour, multiplied by the room colour (white = invisible, darker = stronger lines).")]
    [SerializeField] Color groutShade = new Color(0.8f, 0.8f, 0.8f);

    [Header("Floor look (in Play only)")]
    [Tooltip("The level's floor pattern, tinted by each room's colour.")]
    [SerializeField] FloorPattern floorPattern = FloorPattern.Plain;

    [Tooltip("Under the walls, draw the same pattern without the grout frame, in Wall Cell Color.")]
    [SerializeField] bool patternedWallCells;

    [SerializeField] Color wallCellColor = new Color(0.8f, 0.8f, 0.84f);

    [Tooltip("When the wall cells and the walls are closer than this in brightness, the walls are made darker or lighter.")]
    [SerializeField, Range(0f, 1f)] float minWallContrast = 0.3f;

    const int TilePixels = 64;
    const int Variants = 4;                     // a few pictures of each pattern, so the floor isn't stamped
    const int VariantStepX = 7, VariantStepY = 13;
    Tile[] floorTiles, wallCellTiles;

    const string WallVisualsName = "Wall Visuals";

    string cachedLayout;
    string[] cachedRows;

    string[] Rows
    {
        get
        {
            if (cachedRows == null || cachedLayout != layout)
            {
                cachedLayout = layout;
                cachedRows = layout.Replace("\r", "").Split('\n');
            }
            return cachedRows;
        }
    }

    public int Width => Rows[0].Length;
    public int Height => Rows.Length;

    /// <summary>Document coordinates (x right, y down) to a Unity tilemap cell.</summary>
    public Vector3Int DocToCell(int x, int y) => new Vector3Int(x, Height - 1 - y, 0);

    /// <summary>World position of the centre of a document cell.</summary>
    public Vector3 DocToWorld(int x, int y) => floorTilemap.GetCellCenterWorld(DocToCell(x, y));

    /// <summary>World position of a (possibly fractional) document position.</summary>
    public Vector3 DocToWorld(Vector2 doc) =>
        floorTilemap.transform.TransformPoint(new Vector3(doc.x + Numbers.Half, Height - 1 - doc.y + Numbers.Half, 0f));

    /// <summary>The document cell under a world position (for taps on the map).</summary>
    public Vector2Int WorldToDoc(Vector3 world)
    {
        Vector3 local = floorTilemap.transform.InverseTransformPoint(world);
        return new Vector2Int(Mathf.FloorToInt(local.x), Height - 1 - Mathf.FloorToInt(local.y));
    }

    public Vector2 WorldToDocPosition(Vector3 world)
    {
        Vector3 local = floorTilemap.transform.InverseTransformPoint(world);
        return new Vector2(local.x - Numbers.Half, Height - Numbers.Half - local.y);
    }

    /// <summary>Applies a room tint to one floor tile after building the map.</summary>
    public void SetFloorColor(int x, int y, Color color)
    {
        Vector3Int cell = DocToCell(x, y);
        floorTilemap.SetTileFlags(cell, TileFlags.None);
        floorTilemap.SetColor(cell, color);
    }

    public void EnableWallCollisions3D()
    {
        Transform walls = transform.Find(WallVisualsName);
        if (walls == null) return;

        foreach (Transform wall in walls)
        {
            if (!wall.TryGetComponent(out SpriteRenderer renderer) ||
                wall.TryGetComponent<BoxCollider>(out _)) continue;
            Bounds bounds = renderer.sprite.bounds;
            var collider = wall.gameObject.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = new Vector3(bounds.size.x, bounds.size.y, 1f);
        }
    }

    /// <summary>The layout character at a document cell, e.g. '$' for the target.</summary>
    public char CharAt(int x, int y) => Rows[y][x];

    // The grid logic itself lives in GridMath (PerfectHeist.Core) so it can be unit tested.

    public bool InBounds(Vector2Int c) => GridMath.InBounds(Rows, c);

    /// <summary>A cell characters can stand on: inside the map and not a wall.</summary>
    public bool IsWalkable(Vector2Int c) => GridMath.IsWalkable(Rows, c);

    /// <summary>
    /// Shortest 4-direction path between two document cells (breadth-first search).
    /// Includes both ends. Returns null when the target can't be reached.
    /// </summary>
    public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to) => GridMath.FindPath(Rows, from, to);

    /// <summary>Shortest path that also avoids closed doors (see GridMath.FindPath).</summary>
    public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to, System.Func<Vector2Int, int, bool> blocked) =>
        GridMath.FindPath(Rows, from, to, blocked);

    /// <summary>True when the point (document coordinates) is inside a wall as it is drawn.</summary>
    public bool IsWallAt(Vector2 p) => GridMath.IsWallAt(Rows, p, thinWalls, wallThickness);

    /// <summary>True when nothing blocks the straight line between two document positions.</summary>
    public bool HasLineOfSight(Vector2 a, Vector2 b) => GridMath.HasLineOfSight(Rows, a, b, thinWalls, wallThickness);

    /// <summary>Like HasLineOfSight, with these cells (closed doors) drawn as walls too.</summary>
    public bool HasLineOfSight(Vector2 a, Vector2 b, List<Vector2Int> extraWalls)
    {
        if (extraWalls == null || extraWalls.Count == 0) return HasLineOfSight(a, b);
        return GridMath.HasLineOfSight(RowsWithWalls(extraWalls), a, b, thinWalls, wallThickness);
    }

    /// <summary>The map rows with these cells (closed doors) turned into walls.</summary>
    string[] RowsWithWalls(List<Vector2Int> extraWalls)
    {
        if (extraWalls == null || extraWalls.Count == 0) return Rows;
        string[] rows = (string[])Rows.Clone();
        foreach (Vector2Int c in extraWalls)
        {
            if (!GridMath.InBounds(rows, c)) continue;
            char[] row = rows[c.y].ToCharArray();
            row[c.x] = '#';
            rows[c.y] = new string(row);
        }
        return rows;
    }

    /// <summary>How far a ray from <paramref name="origin"/> travels before hitting a wall (at most maxDistance).</summary>
    public float RayDistance(Vector2 origin, Vector2 direction, float maxDistance) =>
        RayDistance(Rows, origin, direction, maxDistance);

    /// <summary>
    /// Like RayDistance, with these cells (closed doors) drawn as walls too, so a drawn view
    /// stops at a shut door exactly where the detection code stops.
    /// </summary>
    public float RayDistance(Vector2 origin, Vector2 direction, float maxDistance, List<Vector2Int> extraWalls) =>
        RayDistance(RowsWithWalls(extraWalls), origin, direction, maxDistance);

    float RayDistance(string[] rows, Vector2 origin, Vector2 direction, float maxDistance)
    {
        for (float d = RayStep; d < maxDistance; d += RayStep)
            if (GridMath.IsWallAt(rows, origin + direction * d, thinWalls, wallThickness)) return d - RayStep;
        return maxDistance;
    }

    /// <summary>A sight ray is tested every this many cells.</summary>
    const float RayStep = 0.04f;

    /// <summary>
    /// The floor tile to place. In Play it's a white square with a darker frame, so the
    /// floor looks tiled; the room colour (SetFloorColor) tints both, and the frame stays
    /// a darker shade of the room. Each tile draws half the line, its neighbour the other half.
    /// In the editor the plain tile asset is used, so nothing temporary is saved in the scene.
    /// </summary>
    void Awake()
    {
        // Maps built in the editor (the tutorial) still hold the plain tile: swap it for the framed one.
        if (floorTilemap != null && floorTile != null) floorTilemap.SwapTile(floorTile, FloorTile());
    }

    TileBase FloorTile() => FloorTile(0, 0);

    /// <summary>The floor tile of a cell: the level's pattern with a grout frame (a variant picked by position).</summary>
    TileBase FloorTile(int x, int y)
    {
        if (!Application.isPlaying || (groutWidth <= 0f && floorPattern == FloorPattern.Plain)) return floorTile;
        if (floorTiles == null)
        {
            int border = groutWidth <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(groutWidth * TilePixels * Numbers.Half));
            Color tint = floorTile is Tile plain ? plain.color : Color.white;
            floorTiles = MakeTiles(border, tint);
        }
        return floorTiles[Variant(x, y)];
    }

    /// <summary>The tile under a wall: the same pattern with no frame, in the wall-cell colour.</summary>
    TileBase WallCellTile(int x, int y)
    {
        if (!Application.isPlaying || !patternedWallCells) return FloorTile(x, y);
        if (wallCellTiles == null) wallCellTiles = MakeTiles(0, wallCellColor);
        return wallCellTiles[Variant(x, y)];
    }

    static int Variant(int x, int y) => (x * VariantStepX + y * VariantStepY) % Variants;

    Tile[] MakeTiles(int border, Color tint)
    {
        var tiles = new Tile[Variants];
        for (int i = 0; i < Variants; i++)
        {
            Texture2D texture = FloorPatterns.Make(floorPattern, TilePixels, border, groutShade, i);
            tiles[i] = ScriptableObject.CreateInstance<Tile>();
            tiles[i].sprite = Sprite.Create(texture, new Rect(0, 0, TilePixels, TilePixels), Numbers.Middle, TilePixels);
            tiles[i].color = tint;
        }
        return tiles;
    }

    /// <summary>
    /// The wall colour, made darker (or lighter) when the patterned cells under the walls are
    /// too close to it in brightness, so the walls stay easy to see.
    /// </summary>
    Color WallColor
    {
        get
        {
            if (!Application.isPlaying || !patternedWallCells) return wallColor;
            float cell = Brightness(wallCellColor) * FloorPatterns.Brightness(floorPattern);
            float wall = Brightness(wallColor);
            if (Mathf.Abs(cell - wall) >= minWallContrast) return wallColor;
            float target = cell > minWallContrast ? cell - minWallContrast : cell + minWallContrast;
            float factor = wall > 0f ? target / wall : 1f;
            Color c = wallColor * factor;
            c.a = wallColor.a;
            return c;
        }
    }

    // How bright a colour looks to the eye (the standard Rec. 601 luma weights).
    const float LumaRed = 0.299f, LumaGreen = 0.587f, LumaBlue = 0.114f;

    static float Brightness(Color c) => LumaRed * c.r + LumaGreen * c.g + LumaBlue * c.b;

    [ContextMenu("Build Map")]
    public void BuildMap()
    {
        if (floorTilemap == null || wallsTilemap == null || floorTile == null || wallTile == null)
        {
            Debug.LogError("MapBuilder: assign both Tilemaps and both Tiles in the Inspector first.", this);
            return;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCompleteObjectUndo(new Object[] { floorTilemap, wallsTilemap }, "Build Map");
#endif

        floorTilemap.ClearAllTiles();
        wallsTilemap.ClearAllTiles();

        string[] rows = Rows;
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                Vector3Int cell = DocToCell(x, y);
                bool wall = rows[y][x] == '#';
                floorTilemap.SetTile(cell, wall ? WallCellTile(x, y) : FloorTile(x, y));
                if (wall)
                    wallsTilemap.SetTile(cell, wallTile);
            }
        }

        BuildThinWalls();

        if (centerCamera && Camera.main != null)
        {
            Transform cam = Camera.main.transform;
#if UNITY_EDITOR
            if (!Application.isPlaying) Undo.RecordObject(cam, "Center Camera");
#endif
            cam.position = new Vector3(Width * Numbers.Half, Height * Numbers.Half, cam.position.z);
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        Debug.Log($"MapBuilder: built a {Width}x{Height} map.", this);
    }

    bool IsWallCell(int x, int y) => InBounds(new Vector2Int(x, y)) && CharAt(x, y) == '#';

    /// <summary>
    /// Replaces the full wall tiles with thin bars: a small square in the middle of
    /// every wall cell, joined to each neighbouring wall cell by a bar.
    /// </summary>
    void BuildThinWalls()
    {
        Transform old = transform.Find(WallVisualsName);
        if (old != null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) Undo.DestroyObjectImmediate(old.gameObject);
            else
#endif
            Destroy(old.gameObject);
        }

        var wallRenderer = wallsTilemap.GetComponent<TilemapRenderer>();
        bool drawThin = thinWalls && wallLineSprite != null;
        if (thinWalls && wallLineSprite == null)
            Debug.LogWarning("MapBuilder: assign Wall Line Sprite to draw thin walls. Showing full wall tiles instead.", this);
        if (wallRenderer != null) wallRenderer.enabled = !drawThin;
        if (!drawThin) return;

        var root = new GameObject(WallVisualsName).transform;
        root.SetParent(transform, false);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Thin Walls");
#endif

        float t = wallThickness;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (!IsWallCell(x, y)) continue;
                Vector3 here = DocToWorld(new Vector2(x, y));
                AddBar(root, here, new Vector2(t, t));
                if (IsWallCell(x + 1, y))   // joined to the right
                    AddBar(root, DocToWorld(new Vector2(x + Numbers.Half, y)), new Vector2(1f + t, t));
                if (IsWallCell(x, y + 1))   // joined downward (document y grows down)
                    AddBar(root, DocToWorld(new Vector2(x, y + Numbers.Half)), new Vector2(t, 1f + t));
            }
        }
    }

    void AddBar(Transform parent, Vector3 worldPos, Vector2 size)
    {
        var go = new GameObject("Wall");
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;

        Vector2 spriteSize = wallLineSprite.bounds.size;
        go.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = wallLineSprite;
        sr.color = WallColor;
        sr.sortingOrder = 1;
    }
}
