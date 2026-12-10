using UnityEngine;

/// <summary>
/// What a character shows while doing an action (picking a lock, pressing a panel, taking the
/// diamond...): a hand that reaches to the thing it works on, the action's name and a bar that
/// fills until the action is done. Drawn from run time alone, so scrubbing the timeline shows it too.
/// </summary>
public class ActionFx : MonoBehaviour
{
    const int SortingOrder = 20;                        // above the crew
    const float BarWidth = 0.7f, BarHeight = 0.09f;     // world units
    const float AboveHead = 0.12f;                      // between the picture's top and the bar
    const float HandSize = 0.16f;
    const float HandReach = 0.42f;                      // how far out the hand goes toward a neighbouring cell
    const float WorkWiggle = 0.06f, WorkSpeed = 14f;    // the hand moves a little while it works
    const float TextSize = 0.05f;
    const int FontSize = 48;
    const int HandTextureSize = 32;

    static readonly Color BarBack = new Color(0f, 0f, 0f, 0.6f);
    static readonly Color BarFill = new Color(1f, 0.82f, 0.25f, 1f);
    static readonly Color HandColor = new Color(0.98f, 0.82f, 0.68f, 1f);

    static Sprite roundSprite;

    MapBuilder map;
    SpriteRenderer body, back, fill, hand;
    TextMesh caption;

    public void Init(MapBuilder map, SpriteRenderer body)
    {
        this.map = map;
        this.body = body;
        Sprite square = map.WallLineSprite;
        back = MakeSprite("Action bar", square, BarBack, SortingOrder);
        fill = MakeSprite("Action progress", square, BarFill, SortingOrder + 1);
        hand = MakeSprite("Hand", RoundSprite, HandColor, SortingOrder - 1);
        SetSize(hand, Vector2.one * HandSize);

        var text = new GameObject("Action name");
        text.transform.SetParent(transform.parent, false);
        caption = text.AddComponent<TextMesh>();
        caption.anchor = TextAnchor.LowerCenter;
        caption.alignment = TextAlignment.Center;
        caption.fontSize = FontSize;
        caption.characterSize = TextSize;
        caption.color = Color.white;
        text.GetComponent<MeshRenderer>().sortingOrder = SortingOrder + 2;
        Hide();
    }

    /// <summary>
    /// Shows command <paramref name="doing"/> at run time t, or nothing when it is null or not an action.
    /// <paramref name="target"/> is the point the character works on, in document coordinates.
    /// </summary>
    public void Show(Command doing, float t, Vector2 docPos, Vector2? target, bool visible)
    {
        if (map == null) return;
        if (!visible || doing == null || !doing.IsAction || doing.Duration <= 0f)
        {
            Hide();
            return;
        }

        float progress = Mathf.Clamp01((t - doing.StartTime) / doing.Duration);
        Vector3 center = map.DocToWorld(docPos);
        float top = body != null ? body.bounds.extents.y : 0.4f;

        // The bar: a dark back and a fill that grows from the left.
        Vector3 barMiddle = center + new Vector3(0f, top + AboveHead, 0f);
        back.transform.position = barMiddle;
        SetSize(back, new Vector2(BarWidth, BarHeight));
        float filled = BarWidth * progress;
        fill.transform.position = barMiddle + new Vector3((filled - BarWidth) / 2f, 0f, 0f);
        SetSize(fill, new Vector2(Mathf.Max(0.001f, filled), BarHeight));
        caption.transform.position = barMiddle + new Vector3(0f, BarHeight, 0f);
        caption.text = doing.Label;

        // The hand: out toward the target and back for a pick-up, working at it for the rest.
        Vector3 aim = Vector3.down * 0.5f; // the item lies under the feet
        if (target is Vector2 at && (at - docPos).sqrMagnitude > 0.01f)
            aim = (map.DocToWorld(at) - center).normalized;
        float reach = doing is PickupCommand
            ? Mathf.Sin(progress * Mathf.PI) * HandReach
            : HandReach * 0.8f + Mathf.Sin(t * WorkSpeed) * WorkWiggle;
        hand.transform.position = center + aim * reach;

        back.enabled = fill.enabled = hand.enabled = true;
        caption.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (back == null) return;
        back.enabled = fill.enabled = hand.enabled = false;
        caption.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (back != null) Destroy(back.gameObject);
        if (fill != null) Destroy(fill.gameObject);
        if (hand != null) Destroy(hand.gameObject);
        if (caption != null) Destroy(caption.gameObject);
    }

    SpriteRenderer MakeSprite(string name, Sprite sprite, Color color, int order)
    {
        // Not a child of the character: the character's own scale would stretch them.
        var go = new GameObject(name);
        go.transform.SetParent(transform.parent, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    static void SetSize(SpriteRenderer renderer, Vector2 size)
    {
        if (renderer.sprite == null) return;
        Vector2 s = renderer.sprite.bounds.size;
        renderer.transform.localScale = new Vector3(size.x / s.x, size.y / s.y, 1f);
    }

    /// <summary>A plain round dot with a soft edge, made once in code.</summary>
    static Sprite RoundSprite
    {
        get
        {
            if (roundSprite != null) return roundSprite;
            const int size = HandTextureSize;
            var texture = new Texture2D(size, size) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size / 2f) / (size / 2f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            roundSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return roundSprite;
        }
    }
}
