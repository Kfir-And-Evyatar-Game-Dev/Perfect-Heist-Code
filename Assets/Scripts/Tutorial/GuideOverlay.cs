using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tutorial "teacher": darkens the screen except one spot, draws a pulsing
/// halo and a bouncing arrow around it, shows a speech bubble, and only lets
/// taps reach that spot. Can also show an explanation with a "Got it" button.
/// </summary>
public class GuideOverlay : MonoBehaviour
{
    const float Padding = 12f;
    const float HaloWidth = 7f;
    const int Below = 0, Above = 1, LeftSide = 2, RightSide = 3;   // index of each dark panel and halo bar
    const int Sides = 4;                        // dark panels and halo bars: below, above, left, right
    const int OverlaySortOrder = 100;           // above every other screen
    const float DimAlpha = 0.6f;
    const int ArrowFontSize = 80;
    static readonly Vector2 ArrowSize = new Vector2(100f, 100f);
    static readonly Color BubbleColor = new Color(0.98f, 0.97f, 0.92f);
    static readonly Color BubbleTextColor = new Color(0.1f, 0.1f, 0.12f);
    static readonly Color HintColor = new Color(1f, 0.55f, 0.4f);
    const int BubbleFontSize = 38, HintFontSize = 30, SkipFontSize = 28;
    const float BubbleTextSide = 36f, BubbleTextTopBottom = 20f;
    const float BubbleTextRightWithButton = 290f; // room for the "Got it" button
    static readonly Vector2 HintPos = new Vector2(0f, -8f), HintSize = new Vector2(1000f, 40f);
    const float ButtonEdge = 24f, GotItBottom = 20f;
    static readonly Vector2 GotItSize = new Vector2(240f, 80f), SkipSize = new Vector2(260f, 64f);
    const float HintSeconds = 1.8f;
    const float PulseMin = 0.55f, PulseRange = 0.45f, PulseSpeed = 6f;
    const float BobSpeed = 4f, BobHeight = 18f;
    const float ArrowRoomNeeded = 120f, ArrowGap = 55f;
    const float BubbleHeight = 190f, BubbleWidth = 1250f;
    const float BubbleTopGap = 40f, BubbleBottomGap = 60f;

    RectTransform root;
    readonly Image[] dims = new Image[Sides];
    readonly Image[] halo = new Image[Sides];
    Text arrow;
    RectTransform bubble;
    Text bubbleText, hintText;
    Button bubbleButton;
    Action onBubbleButton;
    Action onSkip;
    Func<Rect> holeSource;
    float hintUntil;

    public bool Blocking { get; private set; }
    public bool HasHole => holeSource != null;
    /// <summary>True when taps inside the hole reach the element underneath.</summary>
    public bool PassThrough { get; private set; }
    public Rect HoleScreenRect { get; private set; }

    public static GuideOverlay Create()
    {
        Canvas canvas = UIKit.CreateCanvas("Guide Overlay", OverlaySortOrder);
        var overlay = canvas.gameObject.AddComponent<GuideOverlay>();
        overlay.Build(canvas.transform);
        overlay.Hide();
        return overlay;
    }

    void Build(Transform canvas)
    {
        Image blockerImage = UIKit.NewImage("Blocker", canvas, new Color(0, 0, 0, 0));
        root = blockerImage.rectTransform;
        UIKit.Stretch(root);
        root.gameObject.AddComponent<GuideBlocker>().overlay = this;

        for (int i = 0; i < Sides; i++)
        {
            dims[i] = UIKit.NewImage("Dim", root, new Color(0, 0, 0, DimAlpha));
            dims[i].raycastTarget = false;
            Pivot0(dims[i].rectTransform);
        }
        for (int i = 0; i < Sides; i++)
        {
            halo[i] = UIKit.NewImage("Halo", root, UIKit.Gold);
            halo[i].raycastTarget = false;
            Pivot0(halo[i].rectTransform);
        }

        arrow = UIKit.NewText(root, "▼", ArrowFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        Pivot0(arrow.rectTransform);
        arrow.rectTransform.pivot = UIKit.Middle;
        arrow.rectTransform.sizeDelta = ArrowSize;

        Image b = UIKit.NewImage("Bubble", root, BubbleColor);
        bubble = b.rectTransform;
        bubbleText = UIKit.NewText(bubble, "", BubbleFontSize, TextAnchor.MiddleLeft, BubbleTextColor);
        UIKit.Stretch(bubbleText.rectTransform, BubbleTextSide, BubbleTextTopBottom, BubbleTextSide, BubbleTextTopBottom);
        hintText = UIKit.NewText(bubble, "", HintFontSize, TextAnchor.UpperCenter, HintColor, FontStyle.Bold);
        UIKit.Place(hintText.rectTransform, UIKit.BottomCenter, UIKit.TopCenter, HintPos, HintSize);

        bubbleButton = UIKit.NewButton(bubble, "Got it", () => onBubbleButton?.Invoke(), UIKit.Green);
        UIKit.Place((RectTransform)bubbleButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-ButtonEdge, GotItBottom), GotItSize);

        // Drawn above the dimmed screen, so it can always be tapped.
        Button skipButton = UIKit.NewButton(root, "Skip tutorial", () => onSkip?.Invoke(), UIKit.ButtonColor, SkipFontSize);
        UIKit.Place((RectTransform)skipButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(ButtonEdge, ButtonEdge), SkipSize);
    }

    public void SetSkipAction(Action skip) => onSkip = skip;

    static void Pivot0(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = UIKit.Middle;
        rt.pivot = Vector2.zero;
    }

    // ------------------------------------------------------------------ public API

    /// <summary>Point at a UI element. Only taps on it get through.</summary>
    public void PointAt(RectTransform target, string message) =>
        PointAt(() => UIKit.ScreenRect(target), message);

    /// <summary>Point at any screen rectangle (e.g. a character on the map). Only taps inside it get through.</summary>
    public void PointAt(Func<Rect> screenRect, string message)
    {
        gameObject.SetActive(true);
        Blocking = true;
        PassThrough = true;
        holeSource = screenRect;
        onBubbleButton = null;
        bubbleButton.gameObject.SetActive(false);
        bubbleText.text = message;
        hintText.text = "";
    }

    /// <summary>Highlight something to explain it, with a button. The highlighted thing itself can't be tapped.</summary>
    public void Show(Func<Rect> screenRect, string message, string buttonLabel, Action onButton)
    {
        Explain(message, buttonLabel, onButton);
        holeSource = screenRect;
        PassThrough = false;
    }

    /// <summary>An explanation with a button. Everything else is blocked until it's pressed.</summary>
    public void Explain(string message, string buttonLabel, Action onButton)
    {
        gameObject.SetActive(true);
        Blocking = true;
        PassThrough = false;
        holeSource = null;
        onBubbleButton = onButton;
        bubbleButton.gameObject.SetActive(true);
        UIKit.SetLabel(bubbleButton, buttonLabel);
        bubbleText.text = message;
        hintText.text = "";
    }

    public void Hide()
    {
        Blocking = false;
        holeSource = null;
        gameObject.SetActive(false);
    }

    public void WrongTap()
    {
        hintText.text = "Not there - tap the glowing spot!";
        hintUntil = Time.unscaledTime + HintSeconds;
    }

    // ------------------------------------------------------------------ layout every frame

    void LateUpdate()
    {
        if (!Blocking) return;

        Rect r = root.rect;
        Rect hole;
        if (holeSource != null)
        {
            HoleScreenRect = holeSource();
            hole = ToLocal(HoleScreenRect);
            hole = Rect.MinMaxRect(hole.xMin - Padding, hole.yMin - Padding, hole.xMax + Padding, hole.yMax + Padding);
        }
        else
        {
            hole = new Rect(r.center, Vector2.zero); // no hole: dim everything
        }

        // Four dark panels around the hole.
        SetRect(dims[Below], r.xMin, r.yMin, r.width, Mathf.Max(0, hole.yMin - r.yMin));          // below
        SetRect(dims[Above], r.xMin, hole.yMax, r.width, Mathf.Max(0, r.yMax - hole.yMax));        // above
        SetRect(dims[LeftSide], r.xMin, hole.yMin, Mathf.Max(0, hole.xMin - r.xMin), hole.height);    // left
        SetRect(dims[RightSide], hole.xMax, hole.yMin, Mathf.Max(0, r.xMax - hole.xMax), hole.height); // right

        // Pulsing halo and bouncing arrow.
        bool show = holeSource != null;
        float pulse = PulseMin + PulseRange * Mathf.Sin(Time.unscaledTime * PulseSpeed);
        for (int i = 0; i < Sides; i++)
        {
            halo[i].enabled = show;
            halo[i].color = new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, pulse);
        }
        if (show)
        {
            float w = HaloWidth;
            SetRect(halo[Below], hole.xMin - w, hole.yMin - w, hole.width + Numbers.Twice * w, w);
            SetRect(halo[Above], hole.xMin - w, hole.yMax, hole.width + Numbers.Twice * w, w);
            SetRect(halo[LeftSide], hole.xMin - w, hole.yMin, w, hole.height);
            SetRect(halo[RightSide], hole.xMax, hole.yMin, w, hole.height);
        }

        arrow.enabled = show;
        bool targetLow = hole.center.y < r.center.y;
        if (show)
        {
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * BobSpeed)) * BobHeight;
            bool arrowBelow = hole.yMax + ArrowRoomNeeded > r.yMax; // no room above: point up from below
            arrow.text = arrowBelow ? "▲" : "▼";
            float y = arrowBelow ? hole.yMin - ArrowGap - bob : hole.yMax + ArrowGap + bob;
            arrow.rectTransform.anchoredPosition = new Vector2(hole.center.x, y);
        }

        // Speech bubble on the half of the screen away from the target.
        float bubbleH = BubbleHeight;
        bubble.anchorMin = bubble.anchorMax = UIKit.Middle;
        bubble.pivot = UIKit.Middle;
        bubble.sizeDelta = new Vector2(BubbleWidth, bubbleH);
        float by = show ? (targetLow ? r.yMax - bubbleH * Numbers.Half - BubbleTopGap : r.yMin + bubbleH * Numbers.Half + BubbleBottomGap) : r.center.y;
        bubble.anchoredPosition = new Vector2(r.center.x, by);
        bubbleText.rectTransform.offsetMax = new Vector2(bubbleButton.gameObject.activeSelf ? -BubbleTextRightWithButton : -BubbleTextSide, -BubbleTextTopBottom);

        if (hintText.text.Length > 0 && Time.unscaledTime > hintUntil) hintText.text = "";
    }

    Rect ToLocal(Rect screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen.min, null, out Vector2 a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen.max, null, out Vector2 b);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    static void SetRect(Image img, float x, float y, float w, float h)
    {
        img.rectTransform.anchoredPosition = new Vector2(x, y);
        img.rectTransform.sizeDelta = new Vector2(w, h);
    }
}
