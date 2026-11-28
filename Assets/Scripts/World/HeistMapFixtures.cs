using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dresses a heist map after MapBuilder has built its walls and floor:
/// 1. Paints every room in its own floor colour, from a second text map (Room Layout)
///    that has the same size as the walls map and a letter per cell (A = first room colour, ...).
/// 2. Places the fixtures (safe, display cases, laser beams...) as labelled boxes, each with
///    a trigger collider so the game can detect who stands on it.
/// 3. Fixtures marked "pulse" (laser beams) fade in and out all the time.
/// </summary>
[RequireComponent(typeof(MapBuilder))]
public sealed class HeistMapFixtures : MonoBehaviour
{
    [System.Serializable]
    sealed class Fixture
    {
        public Vector2Int cell;
        public string label;
        public Color color = Color.white;
        public Vector2 size = new Vector2(0.82f, 0.52f);
        public bool pulse;
    }

    [Tooltip("Same size as the walls map. One letter per cell: A = first room colour, B = second, ... Any other character = Default Floor.")]
    [SerializeField, TextArea(8, 16)] string roomLayout;

    [SerializeField] Fixture[] fixtures;

    [Header("Room colours")]
    [Tooltip("Floor colour of room A, B, C... in that order.")]
    [SerializeField]
    Color[] roomColors =
    {
        new Color(0.59f, 0.74f, 0.92f), // A
        new Color(0.72f, 0.75f, 0.81f), // B
        new Color(0.95f, 0.83f, 0.51f), // C
        new Color(0.76f, 0.64f, 0.91f), // D
        new Color(0.96f, 0.74f, 0.47f), // E
        new Color(0.54f, 0.77f, 0.70f), // F
        new Color(0.88f, 0.66f, 0.75f), // G
    };

    [Tooltip("Floor colour of cells that belong to no room (corridors).")]
    [SerializeField] Color defaultFloor = new Color(0.70f, 0.82f, 0.66f);

    [Header("Labels")]
    [Tooltip("Font size of the fixture labels (higher = sharper text).")]
    [SerializeField, Min(1)] int labelFontSize = 48;

    [Tooltip("World size of one font unit. Together with Label Font Size it sets how big the label looks.")]
    [SerializeField, Min(0.001f)] float labelCharacterSize = 0.043f;

    [Header("Drawing order")]
    [Tooltip("Sorting order of the fixture boxes (above the floor, below the characters).")]
    [SerializeField] int fixtureSortingOrder = 3;

    [Tooltip("Sorting order of the labels (above everything on the map).")]
    [SerializeField] int labelSortingOrder = 8;

    [Header("Pulse")]
    [SerializeField, Min(0f)] float pulseSpeed = 5f;

    [Tooltip("Lowest opacity of a pulsing fixture (1 = no fading).")]
    [SerializeField, Range(0f, 1f)] float pulseMinAlpha = 0.45f;

    readonly List<SpriteRenderer> pulses = new();

    void Awake()
    {
        var map = GetComponent<MapBuilder>();
        map.BuildMap();
        PaintRooms(map);
        foreach (Fixture item in fixtures) CreateFixture(map, item);
    }

    void PaintRooms(MapBuilder map)
    {
        string[] rooms = (roomLayout ?? "").Replace("\r", "").Split('\n');
        bool sizeOk = rooms.Length >= map.Height;
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                if (map.CharAt(x, y) == '#') continue;
                bool inside = y < rooms.Length && x < rooms[y].Length;
                if (!inside) sizeOk = false;
                map.SetFloorColor(x, y, inside ? RoomColor(rooms[y][x]) : defaultFloor);
            }
        }

        if (!sizeOk)
        {
            Debug.LogWarning($"{name}: Room Layout is smaller than the map ({map.Width}x{map.Height}). " +
                             "Missing cells got the default floor colour.", this);
        }
    }

    void CreateFixture(MapBuilder map, Fixture item)
    {
        var fixture = new GameObject(item.label);
        fixture.transform.SetParent(transform);
        fixture.transform.position = map.DocToWorld(item.cell);

        var visual = new GameObject("Face");
        visual.transform.SetParent(fixture.transform, false);
        var renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = map.WallLineSprite;
        renderer.color = item.color;
        renderer.sortingOrder = fixtureSortingOrder;
        Vector2 spriteSize = renderer.sprite.bounds.size;
        visual.transform.localScale = new Vector3(item.size.x / spriteSize.x, item.size.y / spriteSize.y, 1);

        var region = fixture.AddComponent<BoxCollider2D>();
        region.isTrigger = true;
        region.size = item.size;

        // Laser beams only pulse; they have no label.
        if (item.pulse)
        {
            pulses.Add(renderer);
            return;
        }

        var label = new GameObject("Label");
        label.transform.SetParent(fixture.transform, false);
        var caption = label.AddComponent<TextMesh>();
        caption.text = item.label;
        caption.anchor = TextAnchor.MiddleCenter;
        caption.alignment = TextAlignment.Center;
        caption.fontSize = labelFontSize;
        caption.characterSize = labelCharacterSize;
        label.GetComponent<MeshRenderer>().sortingOrder = labelSortingOrder;
    }

    void Update()
    {
        float alpha = Mathf.Lerp(pulseMinAlpha, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed));
        foreach (SpriteRenderer beam in pulses)
        {
            Color color = beam.color;
            color.a = alpha;
            beam.color = color;
        }
    }

    Color RoomColor(char room)
    {
        int index = room - 'A';
        return index >= 0 && index < roomColors.Length ? roomColors[index] : defaultFloor;
    }
}
