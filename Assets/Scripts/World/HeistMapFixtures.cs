using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dresses a heist map after MapBuilder has built its walls and floor:
/// 1. Paints every room in its own floor colour, from a second text map (Room Layout)
///    that has the same size as the walls map and a letter per cell (A = first room colour, ...).
/// 2. Places the fixtures (signs, doors, vault, terminal, notes, paintings, laser beams...),
///    each with a picture from Resources/Fixtures (or a plain coloured box), an optional label,
///    and a trigger collider so the game can detect who stands on it.
/// 3. Animates them: laser beams ("pulse") fade in and out, and small lights on a fixture
///    (gate, control panel, computer screen) blink or glow.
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

        [Tooltip("Picture in Resources/Fixtures. Empty = a plain coloured box.")]
        public string art;
        [Tooltip("Size of the picture compared to Size (it keeps its own shape).")]
        public float artScale = 1f;
        [Tooltip("Keep the coloured box behind the picture (it shows through, e.g. a painting's canvas).")]
        public bool colorBehind;
        public bool showLabel = true;
        [Tooltip("Text size compared to the normal label size (smaller for long text on a small note).")]
        public float labelScale = 1f;
        public Color labelColor = Color.white;
        [Tooltip("Label position, in cells from the centre of the fixture.")]
        public Vector2 labelOffset;
        [Tooltip("Small lights on the picture, in cells from its centre.")]
        public Vector2[] lights;
        public Color lightColor = Color.red;
        [Tooltip("On = the lights blink on and off. Off = they glow softly up and down.")]
        public bool lightsBlink = true;
    }

    /// <summary>A light on a fixture and how it animates.</summary>
    struct FixtureLight
    {
        public SpriteRenderer renderer;
        public Color color;
        public bool blink;
        public float phase;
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

    [Header("Lights")]
    [Tooltip("Size of a light on a fixture, in cells.")]
    [SerializeField, Min(0.01f)] float lightSize = 0.22f;
    [Tooltip("Blinks (or glows) per second.")]
    [SerializeField, Min(0f)] float lightSpeed = 1.2f;

    readonly List<SpriteRenderer> pulses = new();
    readonly List<Vector2Int> pulseCells = new();   // the cell of each beam (to go dark when its laser is off)
    LevelSpawner spawner;
    readonly List<FixtureLight> lights = new();
    readonly Dictionary<Vector2Int, Transform> notes = new();

    /// <summary>The paper note drawn on this cell (a fixture with the "Note" picture), or null.</summary>
    public Transform FixtureAt(Vector2Int cell) => notes.TryGetValue(cell, out Transform note) ? note : null;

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
        if (item.art == "Note") notes[item.cell] = fixture.transform;

        var region = fixture.AddComponent<BoxCollider2D>();
        region.isTrigger = true;
        region.size = item.size;

        Sprite art = LoadArt(item.art);
        Vector2 artSize = art != null ? FitInside(art.bounds.size, item.size * item.artScale) : item.size;

        // The coloured box: alone when there's no picture, or behind a picture that lets it show through.
        if (art == null || item.colorBehind)
        {
            Vector2 boxSize = art == null ? item.size : artSize * BoxBehindArt;
            SpriteRenderer box = AddSprite(fixture.transform, "Box", map.WallLineSprite, item.color, boxSize, fixtureSortingOrder);
            if (item.pulse) { pulses.Add(box); pulseCells.Add(item.cell); }
        }
        if (art != null) AddSprite(fixture.transform, "Picture", art, Color.white, artSize, fixtureSortingOrder + PictureLayer);

        if (item.lights != null)
        {
            foreach (Vector2 offset in item.lights)
            {
                SpriteRenderer glow = AddSprite(fixture.transform, "Light", GlowSprite, item.lightColor,
                                                Vector2.one * lightSize, fixtureSortingOrder + LightLayer);
                glow.transform.localPosition = offset;
                lights.Add(new FixtureLight { renderer = glow, color = item.lightColor, blink = item.lightsBlink, phase = Random.value });
            }
        }

        // Laser beams only pulse; they have no label.
        if (item.pulse || !item.showLabel) return;

        var label = new GameObject("Label");
        label.transform.SetParent(fixture.transform, false);
        label.transform.localPosition = item.labelOffset;
        var caption = label.AddComponent<TextMesh>();
        caption.text = item.label;
        caption.anchor = TextAnchor.MiddleCenter;
        caption.alignment = TextAlignment.Center;
        caption.fontSize = labelFontSize;
        caption.characterSize = labelCharacterSize * item.labelScale;
        caption.color = item.labelColor;
        label.GetComponent<MeshRenderer>().sortingOrder = labelSortingOrder;
    }

    static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Color color, Vector2 size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        Vector2 spriteSize = sprite.bounds.size;
        go.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        return renderer;
    }

    /// <summary>The largest size with the picture's own shape that fits inside the box.</summary>
    static Vector2 FitInside(Vector2 picture, Vector2 box)
    {
        float scale = Mathf.Min(box.x / picture.x, box.y / picture.y);
        return picture * scale;
    }

    Sprite LoadArt(string art)
    {
        if (string.IsNullOrEmpty(art)) return null;
        Sprite sprite = Resources.Load<Sprite>("Fixtures/" + art);
        if (sprite == null) Debug.LogWarning($"{name}: no picture Resources/Fixtures/{art}, using a plain box.", this);
        return sprite;
    }

    static Sprite glowSprite;

    /// <summary>A soft round dot, made once in code: bright in the middle, fading to the edge.</summary>
    const float BoxBehindArt = 0.85f;           // the coloured box behind a picture is a bit smaller
    const int PictureLayer = 1, LightLayer = 2; // above the box
    const int GlowTextureSize = 32;
    const float BlinkOnPart = 0.5f, BlinkOffAlpha = 0.15f, GlowMinAlpha = 0.35f;

    static Sprite GlowSprite
    {
        get
        {
            if (glowSprite != null) return glowSprite;
            const int size = GlowTextureSize;
            var texture = new Texture2D(size, size) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + Numbers.Half, y + Numbers.Half), Vector2.one * size * Numbers.Half) / (size * Numbers.Half);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Numbers.Middle, size);
            return glowSprite;
        }
    }

    void Update()
    {
        float alpha = Mathf.Lerp(pulseMinAlpha, 1f, Numbers.Unit(Mathf.Sin(Time.unscaledTime * pulseSpeed)));
        if (spawner == null && pulses.Count > 0) spawner = FindFirstObjectByType<LevelSpawner>();
        for (int i = 0; i < pulses.Count; i++)
        {
            // A beam whose laser is switched off (by the Technician or the terminal) goes dark,
            // both in the run and when the planning timeline is scrubbed.
            Door laser = spawner != null && spawner.World != null ? spawner.World.DoorAt(pulseCells[i]) : null;
            bool off = laser != null && spawner.Clock != null && laser.IsOpenAt(spawner.Clock.CurrentTime);
            Color color = pulses[i].color;
            color.a = off ? 0f : alpha;
            pulses[i].color = color;
        }

        foreach (FixtureLight light in lights)
        {
            float t = Time.unscaledTime * lightSpeed + light.phase;
            float a = light.blink ? (Mathf.Repeat(t, 1f) < BlinkOnPart ? 1f : BlinkOffAlpha) : Mathf.Lerp(GlowMinAlpha, 1f, Numbers.Unit(Mathf.Sin(t * Numbers.FullCircle)));
            Color c = light.color;
            c.a *= a;
            light.renderer.color = c;
        }
    }

    Color RoomColor(char room)
    {
        int index = room - 'A';
        return index >= 0 && index < roomColors.Length ? roomColors[index] : defaultFloor;
    }
}
