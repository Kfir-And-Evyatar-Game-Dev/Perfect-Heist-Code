using UnityEngine;

/// <summary>
/// What a character shows while doing an action: the action's name and a bar that fills until
/// it is done, a speech bubble while the Impostor talks to a guard, and small flickering sparks
/// where the character works (a lock, a panel, the safe...). Drawn from run time alone, so
/// scrubbing the timeline shows it too.
/// </summary>
public class ActionFx : MonoBehaviour
{
    const int SortingOrder = 20;                        // above the crew
    const float BarWidth = 0.7f, BarHeight = 0.09f;     // world units
    const float AboveHead = 0.12f;                      // between the picture's top and the bar
    const float TextSize = 0.05f;
    const int FontSize = 48;
    const float DefaultHalfHeight = 0.4f;               // half the picture's height when there is no picture
    const float MinDrawnSize = 0.001f;                  // a sprite is never scaled to exactly zero
    const float SameSpot = 0.01f;                       // squared distance under which the target is the character's own cell

    // The speech bubble beside the head, toward the one she talks to.
    static readonly Vector2 BubbleSize = new Vector2(0.38f, 0.22f);
    const float BubbleSide = 0.3f, BubbleUp = 0.05f;
    const float DotsPerSecond = 3f;
    const int MaxDots = 3;                              // the dots count 1, 2, 3, 1, 2, 3...
    const float BubbleTextSize = 0.06f;

    // Sparks: short lines that flicker at the point being worked on.
    const int SparkCount = 4;
    const float SparkLength = 0.12f, SparkWidth = 0.025f;
    const float SparkDistance = 0.45f;                  // from the character toward the target (cells)
    const float SparkSpread = 0.1f, SparkSpeed = 9f;
    const float SparkStagger = 1.7f;                    // phase gap between sparks, so they don't blink together
    const float SparkLitPart = 0.55f;                   // part of its cycle a spark is lit
    const int SparkDistanceSalt = 7;                    // a second, different Hash for the distance

    // Panic after the alarm: a yellow warning sign with a red edge and a "!" above the head,
    // that pops up and then keeps pulsing while the character runs for the van.
    const float PanicSize = 0.36f, PanicEdge = 0.07f;   // world units (the sign is a square turned 45 degrees)
    const float PanicUp = 0.32f;                        // above the top of the picture
    const float PanicPopSeconds = 0.25f, PanicOvershoot = 0.35f;
    const float PanicPulsePerSecond = 4f, PanicPulse = 0.12f;
    const float PanicTextSize = 0.075f;
    const float DiamondTurn = 45f;                      // a square turned this many degrees looks like a road sign
    const float FullTurn = Numbers.FullTurnDegrees;
    static readonly Color PanicEdgeColor = new Color(0.86f, 0.15f, 0.15f, 1f);
    static readonly Color PanicFillColor = new Color(1f, 0.84f, 0.2f, 1f);

    static readonly Color BarBack = new Color(0f, 0f, 0f, 0.6f);
    static readonly Color BarFill = new Color(1f, 0.82f, 0.25f, 1f);
    static readonly Color SparkColor = new Color(1f, 0.9f, 0.45f, 1f);
    static readonly Color BubbleColor = new Color(1f, 1f, 1f, 0.95f);

    // Draw order of the parts, from the back: sparks, bar and bubble, progress, panic edge, panic fill, "!".
    const int SparkLayer = SortingOrder - 1, BarLayer = SortingOrder, FillLayer = SortingOrder + 1;
    const int PanicEdgeLayer = SortingOrder + 3, PanicFillLayer = SortingOrder + 4, PanicMarkLayer = SortingOrder + 5;
    const int TextLayer = SortingOrder + 2;

    MapBuilder map;
    SpriteRenderer body, back, fill, bubble, panicEdge, panicFill;
    TextMesh panicMark;
    readonly SpriteRenderer[] sparks = new SpriteRenderer[SparkCount];
    TextMesh caption, dots;

    public void Init(MapBuilder map, SpriteRenderer body)
    {
        this.map = map;
        this.body = body;
        Sprite square = map.WallLineSprite;
        back = MakeSprite("Action bar", square, BarBack, BarLayer);
        fill = MakeSprite("Action progress", square, BarFill, FillLayer);
        bubble = MakeSprite("Speech bubble", square, BubbleColor, BarLayer);
        SetSize(bubble, BubbleSize);
        for (int i = 0; i < SparkCount; i++)
            sparks[i] = MakeSprite("Spark", square, SparkColor, SparkLayer);

        panicEdge = MakeSprite("Panic sign edge", square, PanicEdgeColor, PanicEdgeLayer);
        panicFill = MakeSprite("Panic sign", square, PanicFillColor, PanicFillLayer);
        panicMark = MakeText("Panic mark", TextAnchor.MiddleCenter, PanicTextSize, Color.black);
        panicMark.GetComponent<MeshRenderer>().sortingOrder = PanicMarkLayer;
        panicMark.text = "!";
        ShowPanic(false, 0f, Vector2.zero);

        caption = MakeText("Action name", TextAnchor.LowerCenter, TextSize, Color.white);
        dots = MakeText("Speech", TextAnchor.MiddleCenter, BubbleTextSize, Color.black);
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
        float top = body != null ? body.bounds.extents.y : DefaultHalfHeight;

        // The bar: a dark back and a fill that grows from the left.
        Vector3 barMiddle = center + new Vector3(0f, top + AboveHead, 0f);
        back.transform.position = barMiddle;
        SetSize(back, new Vector2(BarWidth, BarHeight));
        float filled = BarWidth * progress;
        fill.transform.position = barMiddle + new Vector3((filled - BarWidth) * Numbers.Half, 0f, 0f);
        SetSize(fill, new Vector2(Mathf.Max(MinDrawnSize, filled), BarHeight));
        caption.transform.position = barMiddle + new Vector3(0f, BarHeight, 0f);
        caption.text = doing.Label;
        back.enabled = fill.enabled = true;
        caption.gameObject.SetActive(true);

        Vector3 aim = Vector3.zero;
        if (target is Vector2 at && (at - docPos).sqrMagnitude > SameSpot)
            aim = (map.DocToWorld(at) - center).normalized;

        bool talking = doing is DistractCommand;
        bool working = !talking && !(doing is PickupCommand) && aim != Vector3.zero;
        ShowBubble(talking, center, top, aim, t);
        ShowSparks(working, center + aim * SparkDistance * CellSize, t);
    }

    /// <summary>
    /// The warning sign over the head of a character running for the van after the alarm.
    /// <paramref name="since"/>: seconds since the alarm (it pops up, then pulses).
    /// </summary>
    public void ShowPanic(bool on, float since, Vector2 docPos)
    {
        if (panicEdge == null) return;
        panicEdge.enabled = panicFill.enabled = on;
        panicMark.gameObject.SetActive(on);
        if (!on || map == null) return;

        float pop = Mathf.Clamp01(since / PanicPopSeconds);
        float scale = pop < 1f
            ? pop * (1f + PanicOvershoot * Mathf.Sin(pop * Mathf.PI))
            : 1f + PanicPulse * Mathf.Sin((since - PanicPopSeconds) * PanicPulsePerSecond * Numbers.FullCircle);
        float top = body != null ? body.bounds.extents.y : DefaultHalfHeight;
        Vector3 at = map.DocToWorld(docPos) + new Vector3(0f, top + PanicUp, 0f);
        var turned = Quaternion.Euler(0f, 0f, DiamondTurn);
        float side = PanicSize * scale / Numbers.Sqrt2;
        panicEdge.transform.SetPositionAndRotation(at, turned);
        SetSize(panicEdge, Vector2.one * side);
        panicFill.transform.SetPositionAndRotation(at, turned);
        SetSize(panicFill, Vector2.one * Mathf.Max(MinDrawnSize, side - PanicEdge * scale));
        panicMark.transform.position = at;
        panicMark.characterSize = PanicTextSize * scale;
    }

    /// <summary>A bubble with dots that come and go, on the side of the one she talks to.</summary>
    void ShowBubble(bool on, Vector3 center, float top, Vector3 aim, float t)
    {
        bubble.enabled = on;
        dots.gameObject.SetActive(on);
        if (!on) return;
        float side = aim.x < 0f ? -1f : 1f;
        Vector3 at = center + new Vector3(side * BubbleSide, top * Numbers.Half + BubbleUp, 0f);
        bubble.transform.position = at;
        dots.transform.position = at;
        int count = 1 + (int)(t * DotsPerSecond) % MaxDots;
        dots.text = new string('.', count);
    }

    /// <summary>Short lines that jump around the work point, like sparks from a tool.</summary>
    void ShowSparks(bool on, Vector3 at, float t)
    {
        for (int i = 0; i < SparkCount; i++)
        {
            SpriteRenderer spark = sparks[i];
            // Each spark lights up for part of its own cycle, at a place that changes every cycle.
            float phase = t * SparkSpeed + i * SparkStagger;
            int cycle = Mathf.FloorToInt(phase);
            bool lit = on && phase - cycle < SparkLitPart;
            spark.enabled = lit;
            if (!lit) continue;
            float angle = Hash(cycle, i) * FullTurn;
            Vector3 offset = Quaternion.Euler(0f, 0f, angle) * Vector3.right * SparkSpread * Hash(cycle, i + SparkDistanceSalt);
            spark.transform.SetPositionAndRotation(at + offset, Quaternion.Euler(0f, 0f, angle));
            SetSize(spark, new Vector2(SparkLength, SparkWidth));
        }
    }

    /// <summary>A number in 0..1 that looks random but is always the same for the same inputs.</summary>
    const float HashA = 12.9898f, HashB = 78.233f, HashScale = 43758.5453f;   // the usual sin-hash: fract(sin(x) * big)

    static float Hash(int a, int b)
    {
        float x = Mathf.Sin(a * HashA + b * HashB) * HashScale;
        return x - Mathf.Floor(x);
    }

    float CellSize => map != null ? Vector3.Distance(map.DocToWorld(Vector2.zero), map.DocToWorld(Vector2.right)) : 1f;

    public void Hide()
    {
        if (back == null) return;
        back.enabled = fill.enabled = bubble.enabled = false;
        foreach (SpriteRenderer spark in sparks) spark.enabled = false;
        caption.gameObject.SetActive(false);
        dots.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (back != null) Destroy(back.gameObject);
        if (fill != null) Destroy(fill.gameObject);
        if (bubble != null) Destroy(bubble.gameObject);
        foreach (SpriteRenderer spark in sparks)
            if (spark != null) Destroy(spark.gameObject);
        if (caption != null) Destroy(caption.gameObject);
        if (dots != null) Destroy(dots.gameObject);
        if (panicEdge != null) Destroy(panicEdge.gameObject);
        if (panicFill != null) Destroy(panicFill.gameObject);
        if (panicMark != null) Destroy(panicMark.gameObject);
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

    TextMesh MakeText(string name, TextAnchor anchor, float size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform.parent, false);
        var text = go.AddComponent<TextMesh>();
        text.anchor = anchor;
        text.alignment = TextAlignment.Center;
        text.fontSize = FontSize;
        text.characterSize = size;
        text.color = color;
        text.fontStyle = FontStyle.Bold;
        go.GetComponent<MeshRenderer>().sortingOrder = TextLayer;
        return text;
    }

    static void SetSize(SpriteRenderer renderer, Vector2 size)
    {
        if (renderer.sprite == null) return;
        Vector2 s = renderer.sprite.bounds.size;
        renderer.transform.localScale = new Vector3(size.x / s.x, size.y / s.y, 1f);
    }
}
