using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The opening "motion comic" (about 30 seconds): five illustrations that tell the backstory,
/// each with a slow camera move and a caption, then Sophie's letter written word by word on
/// a sheet of paper. Shown once on the first launch, then the game goes straight to the heist
/// menu; the "Story" button there plays it again.
/// Tap = next picture (or finish writing the letter). "Skip" goes straight to the menu.
/// </summary>
public class OpeningScreen : MonoBehaviour
{
    /// <summary>Given by ScreenBootstrap.</summary>
    public HeistSession Session { get; set; }

    // Layout, in pixels at the 1920x1080 reference resolution.
    const float PictureAspect = 16f / 9f;       // the panel pictures are 16:9
    const int LetterMinFontSize = 24;
    const float CaptionBarAlpha = 0.75f, CaptionOutlineAlpha = 0.9f, SkipAlpha = 0.6f;
    static readonly Vector2 CaptionBarSize = new Vector2(4000f, 180f); // wider than any screen
    const float CaptionSideMargin = 1080f;      // half the caption bar width minus the text width
    const int SkipFontSize = 30, ContinueFontSize = 36;
    const float SkipEdge = 30f, ContinueEdge = 40f;
    static readonly Vector2 SkipSize = new Vector2(200f, 70f), ContinueSize = new Vector2(300f, 90f);

    // The letter's slow zoom.
    static readonly Vector2 LetterFocus = new Vector2(0.48f, 0.5f);
    const float LetterZoomFrom = 1.05f, LetterZoomTo = 1.12f, LetterZoomSeconds = 15f;
    const float MinFade = 0.01f;                // never divide by a zero fade time

    [System.Serializable]
    public class Panel
    {
        [Tooltip("Image in Resources/Opening.")]
        public string image;
        [TextArea(1, 3)] public string caption;
        [Min(0.5f)] public float seconds = 4f;
        [Tooltip("Zoom at the start and at the end of the panel (1 = whole picture).")]
        public float zoomFrom = 1f, zoomTo = 1.12f;
        [Tooltip("Point the camera zooms toward, 0..1 across the picture (0,0 = bottom left).")]
        public Vector2 focus = UIKit.Middle;
    }

    [SerializeField]
    List<Panel> panels = new List<Panel>
    {
        new Panel { image = "City", caption = "Heysterport. Three years ago.", focus = new Vector2(0.62f, 0.45f), zoomTo = 1.18f },
        new Panel { image = "Swap", caption = "Someone swapped the Heart of Heysterport for a fake...", focus = new Vector2(0.5f, 0.55f), zoomTo = 1.2f },
        new Panel { image = "Newspaper", caption = "...and Sophie Alvarez, the greatest heist planner in town, took the fall.", focus = new Vector2(0.5f, 0.55f), zoomFrom = 1.15f, zoomTo = 1f },
        new Panel { image = "Kushobayev", caption = "Alex Kushobayev. Owner of Kushobayev Security. He guards the whole city.", focus = new Vector2(0.45f, 0.55f), zoomTo = 1.15f },
        new Panel { image = "Hideout", caption = "Today, Sophie's old crew got a letter.", focus = new Vector2(0.46f, 0.45f), zoomTo = 1.2f, seconds = 4.5f },
    };

    [Header("Panels")]
    [Tooltip("Seconds of the fade in and the fade out of every picture.")]
    [SerializeField, Min(0f)] float fadeSeconds = 0.5f;
    [SerializeField, Min(10)] int captionSize = 54;

    [Header("Letter")]
    [SerializeField] string letterImage = "Letter";
    [SerializeField, TextArea(6, 12)]
    string letter =
        "Kids,\n\n" +
        "The diamond in the museum is a fake. Kushobayev swapped it, staged the break-in and put me in here.\n\n" +
        "I taught you everything I know. Practise in the garage first, then follow the money.\n\n" +
        "Clear my name.\n\n" +
        "                                    - S.";
    [Tooltip("Words written per second.")]
    [SerializeField, Min(0.5f)] float wordsPerSecond = 4.5f;
    [Tooltip("Handwriting font in Resources/Fonts (falls back to the normal font).")]
    [SerializeField] string handwritingFont = "Handwriting";
    [Tooltip("Largest letter size; it shrinks by itself if the letter doesn't fit on the paper.")]
    [SerializeField, Min(10)] int letterSize = 58;
    [SerializeField] Color ink = new Color(0.10f, 0.12f, 0.30f);
    [Tooltip("Part of the letter picture (0..1) where the blank paper is: x min, y min, x max, y max.")]
    [SerializeField] Vector4 paperArea = new Vector4(0.375f, 0.17f, 0.675f, 0.74f);
    [Tooltip("The paper in the picture is slightly tilted; the writing is turned by the same angle.")]
    [SerializeField] float paperTilt = -3f;

    RectTransform zoomRoot;
    Image picture;
    CanvasGroup pictureGroup;
    Text caption, letterText;
    Button continueButton;
    readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    int index;               // current panel; panels.Count = the letter
    float panelStart;
    float letterStart;
    bool letterDone;

    void Start()
    {
        // In a build, the story plays once for each account, right after signing in. In the editor,
        // pressing Play in this scene always shows it, so it can be checked while working on it.
        if (!Session.ReplayOpening && PlayerProgress.WaitingForSignIn)
        {
            SceneFlow.ShowMainMenu();   // sign in first; the story plays right after
            return;
        }
        if (PlayerProgress.OpeningSeen && !Session.ReplayOpening && !Application.isEditor)
        {
            Finish();
            return;
        }
        Session.ReplayOpening = false;
        Build();
        ShowPanel(0);
    }

    void Build()
    {
        Transform canvas = UIKit.CreateCanvas("Opening").transform;
        Image bg = UIKit.NewImage("Black", canvas, Color.black);
        UIKit.Stretch(bg.rectTransform);

        // The picture covers the whole screen (cut at the edges if the screen isn't 16:9),
        // inside a parent that zooms around the panel's focus point.
        zoomRoot = UIKit.NewRect("Zoom", canvas);
        picture = UIKit.NewImage("Picture", zoomRoot, Color.white);
        picture.raycastTarget = false;
        var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = PictureAspect;
        pictureGroup = zoomRoot.gameObject.AddComponent<CanvasGroup>();

        // Handwriting, placed on the blank part of the letter paper (moves and zooms with the picture).
        letterText = UIKit.NewText(picture.rectTransform, "", letterSize, TextAnchor.UpperLeft, ink);
        Font hand = Resources.Load<Font>("Fonts/" + handwritingFont);
        if (hand != null) letterText.font = hand;
        RectTransform lt = letterText.rectTransform;
        lt.anchorMin = new Vector2(paperArea.x, paperArea.y);
        lt.anchorMax = new Vector2(paperArea.z, paperArea.w);
        lt.offsetMin = lt.offsetMax = Vector2.zero;
        lt.localEulerAngles = new Vector3(0f, 0f, paperTilt);
        letterText.supportRichText = true;
        letterText.fontStyle = FontStyle.Bold;
        letterText.verticalOverflow = VerticalWrapMode.Truncate; // needed for best fit
        letterText.resizeTextForBestFit = true;
        letterText.resizeTextMinSize = LetterMinFontSize;
        letterText.resizeTextMaxSize = letterSize;
        letterText.gameObject.SetActive(false);

        // Caption bar at the bottom.
        Image bar = UIKit.NewImage("Caption bar", canvas, new Color(0f, 0f, 0f, CaptionBarAlpha));
        UIKit.Place(bar.rectTransform, UIKit.BottomCenter, UIKit.BottomCenter, Vector2.zero, CaptionBarSize);
        bar.raycastTarget = false;
        caption = UIKit.NewText(bar.transform, "", captionSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UIKit.Stretch(caption.rectTransform, CaptionSideMargin, 0, CaptionSideMargin, 0);
        caption.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, CaptionOutlineAlpha);

        // Tap anywhere = next. Must be under the buttons.
        Button tap = UIKit.NewImage("Tap", canvas, Color.clear).gameObject.AddComponent<Button>();
        UIKit.Stretch((RectTransform)tap.transform);
        tap.transition = Selectable.Transition.None;
        tap.onClick.AddListener(Next);

        Button skip = UIKit.NewButton(canvas, "Skip  >>", Finish, new Color(0f, 0f, 0f, SkipAlpha), SkipFontSize);
        UIKit.Place((RectTransform)skip.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-SkipEdge, -SkipEdge), SkipSize);

        continueButton = UIKit.NewButton(canvas, "Continue  >", Finish, UIKit.Green, ContinueFontSize);
        UIKit.Place((RectTransform)continueButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-ContinueEdge, ContinueEdge), ContinueSize);
        continueButton.gameObject.SetActive(false);
    }

    void ShowPanel(int i)
    {
        index = i;
        panelStart = Time.time;
        bool isLetter = index >= panels.Count;
        picture.sprite = Load(isLetter ? letterImage : panels[index].image);
        caption.transform.parent.gameObject.SetActive(!isLetter);
        if (!isLetter) caption.text = panels[index].caption;

        if (isLetter)
        {
            letterStart = Time.time;
            letterDone = false;
            letterText.text = OpeningMath.WrittenText(letter, 0);
            letterText.gameObject.SetActive(true);
            SetFocus(LetterFocus);
        }
        else
        {
            SetFocus(panels[index].focus);
        }
    }

    /// <summary>Zooms around a point of the screen: the parent's pivot sits on it, then the edges are stretched again.</summary>
    void SetFocus(Vector2 focus)
    {
        zoomRoot.pivot = focus;
        UIKit.Stretch(zoomRoot);
    }

    void Update()
    {
        if (zoomRoot == null) return;
        float elapsed = Time.time - panelStart;

        if (index < panels.Count)
        {
            Panel p = panels[index];
            pictureGroup.alpha = OpeningMath.PanelAlpha(elapsed, p.seconds, fadeSeconds);
            caption.color = new Color(1f, 1f, 1f, pictureGroup.alpha);
            float zoom = Mathf.Lerp(p.zoomFrom, p.zoomTo, OpeningMath.MoveProgress(elapsed, p.seconds));
            zoomRoot.localScale = new Vector3(zoom, zoom, 1f);
            if (elapsed >= p.seconds) ShowPanel(index + 1);
            return;
        }

        // The letter: fade in, then Sophie's words appear one by one.
        pictureGroup.alpha = Mathf.Clamp01(elapsed / Mathf.Max(MinFade, fadeSeconds));
        zoomRoot.localScale = Vector3.one * Mathf.Lerp(LetterZoomFrom, LetterZoomTo, OpeningMath.MoveProgress(elapsed, LetterZoomSeconds));
        if (!letterDone)
        {
            int words = OpeningMath.WordsWritten(letter, Time.time - letterStart - fadeSeconds, wordsPerSecond);
            letterText.text = OpeningMath.WrittenText(letter, words);
            if (words >= OpeningMath.CountWords(letter)) FinishLetter();
        }
    }

    /// <summary>Tap: jump to the next picture, or finish writing the letter at once.</summary>
    void Next()
    {
        if (index < panels.Count) ShowPanel(index + 1);
        else if (!letterDone) FinishLetter();
    }

    void FinishLetter()
    {
        letterDone = true;
        letterText.text = letter;
        continueButton.gameObject.SetActive(true);
    }

    void Finish()
    {
        PlayerProgress.OpeningSeen = true;
        SceneFlow.ShowMainMenu();
    }

    Sprite Load(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (!sprites.TryGetValue(name, out Sprite s))
        {
            s = Resources.Load<Sprite>("Opening/" + name);
            if (s == null) Debug.LogWarning($"Opening: no picture Resources/Opening/{name}.", this);
            sprites[name] = s;
        }
        return s;
    }
}
