using UnityEngine;

/// <summary>
/// Shows a character from the front, the back or the side, depending on where it faces,
/// and alternates two walking frames while it moves. The 9 frames of a character are
/// loaded from Resources/Walk/&lt;Sprite Set&gt;_&lt;Front|Back|Side&gt;_&lt;Idle|Walk1|Walk2&gt;.
/// Side frames face right and are mirrored for walking left.
/// If a character has no frames yet, its single picture is left as it is.
/// </summary>
public class WalkAnimator : MonoBehaviour
{
    [Tooltip("Name at the start of the frame files, e.g. Hacker for Hacker_Front_Idle.")]
    [SerializeField] string spriteSet;

    [Tooltip("Walking frames shown per second (each one is a step).")]
    [SerializeField, Min(0.1f)] float stepsPerSecond = 4f;

    [Tooltip("Frame pixels per map cell. Higher = smaller on the map.")]
    [SerializeField, Min(1f)] float pixelsPerCell = 350f;

    [SerializeField] SpriteRenderer body;

    static readonly string[] Views = { "Front", "Back", "Side" };
    static readonly string[] Poses = { "Idle", "Walk1", "Walk2" };

    Sprite[,] frames; // [view, pose]

    /// <summary>True when all the frames of the sprite set were found.</summary>
    public bool HasFrames => frames != null;

    public void Setup(SpriteRenderer renderer, string set)
    {
        body = renderer;
        spriteSet = set;
        frames = Load(set);
    }

    void Awake()
    {
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        if (frames == null && !string.IsNullOrEmpty(spriteSet)) frames = Load(spriteSet);
    }

    /// <summary>Picks the frame for this facing (document coordinates, y down) and moment.</summary>
    public void Show(Vector2 facing, bool moving, float time)
    {
        if (frames == null || body == null) return;
        FacingView view = WalkMath.ViewFor(facing, out bool flip);
        body.sprite = frames[(int)view, WalkMath.Frame(moving, time, stepsPerSecond)];
        body.flipX = flip;
    }

    Sprite[,] Load(string set)
    {
        var result = new Sprite[Views.Length, Poses.Length];
        for (int v = 0; v < Views.Length; v++)
        {
            for (int p = 0; p < Poses.Length; p++)
            {
                Sprite source = Resources.Load<Sprite>($"Walk/{set}_{Views[v]}_{Poses[p]}");
                if (source == null) return null;
                // Rewrap at map size; the imported sprite uses 100 pixels per unit.
                result[v, p] = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0.5f), pixelsPerCell);
            }
        }
        return result;
    }
}
