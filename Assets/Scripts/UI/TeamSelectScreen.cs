using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Crew screen: five character cards. Tapping a card opens a small window with the
/// character's abilities and an "Add to crew" button. Characters that aren't part of
/// this heist are shown as dark silhouettes. In the tutorial a guide walks the player
/// through choosing the Hacker and the Sneak.
/// </summary>
public class TeamSelectScreen : MonoBehaviour
{
    // Layout, in pixels at the 1920x1080 reference resolution.
    const float Edge = 40f;                    // gap from the screen and window edges
    const float BottomEdge = 50f, WideEdge = 80f;
    static readonly Vector2 BackButtonSize = new Vector2(220f, 80f), ShowGuideButtonSize = new Vector2(260f, 80f);
    const int TitleFontSize = 80, SubtitleFontSize = 34, CrewFontSize = 40, StartFontSize = 38;
    static readonly Vector2 TitleSize = new Vector2(1200f, 110f);
    const float SubtitleY = -160f;
    static readonly Vector2 SubtitleSize = new Vector2(1700f, 60f);
    const float CardRowY = 20f, CardSpacing = 30f;
    static readonly Vector2 CardRowSize = new Vector2(1760f, 520f);
    static readonly Vector2 CrewTextSize = new Vector2(600f, 90f), StartButtonSize = new Vector2(420f, 100f);

    // Character cards.
    const float CardPortraitTop = 30f, CardNameBottom = 40f, BadgeTop = 20f;
    static readonly Vector2 CardPortraitSize = new Vector2(240f, 300f), CardNameSize = new Vector2(320f, 120f), BadgeSize = new Vector2(200f, 50f);
    const int CardNameFontSize = 40, BadgeFontSize = 28;
    static readonly Color LockedCardColor = new Color(0.11f, 0.12f, 0.16f);
    static readonly Color LockedPortraitColor = new Color(0.06f, 0.06f, 0.08f);

    // Character info window.
    const float InfoShade = 0.6f;
    static readonly Vector2 InfoSize = new Vector2(1100f, 560f);
    static readonly Vector2 InfoPortraitPos = new Vector2(50f, 20f), InfoPortraitSize = new Vector2(320f, 420f);
    static readonly Color LockedInfoPortraitColor = new Color(0.08f, 0.08f, 0.1f);
    const float InfoTextX = 420f;              // text column right of the portrait
    const float InfoTextWidth = 640f;
    const float InfoNameY = -40f, InfoTaglineY = -125f, InfoSkillsY = -195f, InfoAbilitiesY = -250f, InfoNoteY = 130f;
    const float InfoNameHeight = 80f, InfoLineHeight = 50f, InfoAbilitiesHeight = 130f;   // ends where the note starts
    const int InfoNameFontSize = 64, InfoTaglineFontSize = 32, InfoSkillsFontSize = 34, InfoNoteFontSize = 30, AddFontSize = 36;
    const int MaxTextShrink = 2;               // long skill text may shrink to half its size
    static readonly Color InfoNoteColor = new Color(1f, 0.6f, 0.4f);
    static readonly Vector2 AddButtonSize = new Vector2(380f, 90f), CloseButtonSize = new Vector2(200f, 90f);

    [Header("Tutorial briefing")]
    [SerializeField, TextArea(2, 5)]
    string storyBrief = "Sophie Alvarez was framed for stealing Heysterport's diamond. " +
                        "Her letter says the display diamond is a fake. The trail leads to Kushobayev Security.";
    [SerializeField, TextArea(2, 5)]
    string practiceBrief = "First, rehearse in the garage. Tap the Hacker to start your crew. " +
                        "Take your time planning, then press RUN to watch both timelines play together.";

    /// <summary>Given by ScreenBootstrap.</summary>
    public HeistSession Session { get; set; }

    LevelInfo level;
    readonly List<CharacterRole> crew = new List<CharacterRole>();
    readonly Dictionary<CharacterRole, RectTransform> cards = new Dictionary<CharacterRole, RectTransform>();
    readonly Dictionary<CharacterRole, GameObject> inCrewBadges = new Dictionary<CharacterRole, GameObject>();

    // The abilities window.
    GameObject popup;
    Image popupPortrait;
    Text popupName, popupTagline, popupAbilities, popupNote;
    Button addButton;
    CharacterInfo shown;

    Text crewText;
    Text subtitle;
    OnlineCrewSelection online;
    System.Action leaveRoom;
    readonly Dictionary<CharacterRole, Text> ownershipLabels = new();
    Button startButton;
    Button showGuideButton;   // only in the tutorial, after the guide was skipped

    void Start()
    {
        if (online != null) return;
        level = Session.CurrentLevel;
        RestoreCrew();
        Build(UIKit.CreateCanvas("Crew Select").transform);
        Refresh();
        if (level.isTutorial) RunTutorialGuide();
    }

    /// <summary>Starts with the crew the signed-in player last used here. The tutorial guide needs an empty crew.</summary>
    void RestoreCrew()
    {
        CloudProgress.LevelResult result = CloudProgress.ResultOf(level);
        if (level.isTutorial || result == null) return;
        foreach (CharacterRole role in result.LastCrew)
            if (level.Allows(role) && !crew.Contains(role) && crew.Count < level.teamSize) crew.Add(role);
    }

    /// <summary>The same screen inside an online room: the two players share the crew between them.</summary>
    public void OpenOnline(Transform parent, LevelInfo chosen, OnlineCrewSelection selection, System.Action leave)
    {
        level = chosen;
        online = selection;
        leaveRoom = leave;
        Build(parent);
        online.Changed += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (online != null) online.Changed -= Refresh;
    }

    // ------------------------------------------------------------------ actions

    void OpenInfo(CharacterInfo info)
    {
        shown = info;
        Sprite portrait = CharacterCatalog.Portrait(info);
        bool available = level.Allows(info.role);
        popupPortrait.sprite = portrait;
        popupPortrait.color = available ? Color.white : LockedInfoPortraitColor;
        popupName.text = info.name;
        popupTagline.text = info.tagline;
        popupAbilities.text = "• " + string.Join("\n• ", info.abilities);
        popup.SetActive(true);
        Refresh();
    }

    void ToggleShown()
    {
        if (shown == null) return;
        if (online != null)
        {
            online.Choose(shown.role);
            popup.SetActive(false);
            return;
        }
        if (crew.Contains(shown.role)) crew.Remove(shown.role);
        else if (crew.Count < level.teamSize) crew.Add(shown.role);
        popup.SetActive(false);
        Refresh();
    }

    void Refresh()
    {
        if (online != null)
        {
            RefreshOnline();
            return;
        }
        if (showGuideButton != null) showGuideButton.gameObject.SetActive(GuideRunner.AreSkipped(Session));
        foreach (var pair in inCrewBadges) pair.Value.SetActive(crew.Contains(pair.Key));
        crewText.text = $"Crew: {crew.Count} / {level.teamSize}";
        startButton.interactable = crew.Count == level.teamSize;

        if (shown != null)
        {
            bool available = level.Allows(shown.role);
            bool inCrew = crew.Contains(shown.role);
            addButton.interactable = available && (inCrew || crew.Count < level.teamSize);
            UIKit.SetLabel(addButton, inCrew ? "Remove from crew" : "Add to crew");
            popupNote.text = !available ? "Not part of this heist." :
                             (!inCrew && crew.Count >= level.teamSize ? "Your crew is full." : "");
        }
    }

    void RefreshOnline()
    {
        foreach (var pair in inCrewBadges)
        {
            bool assigned = online.Assigned(pair.Key);
            bool yours = online.Yours(pair.Key);
            pair.Value.SetActive(assigned);
            pair.Value.GetComponent<Image>().color = yours ? UIKit.Green : UIKit.ButtonColor;
            ownershipLabels[pair.Key].text = yours ? "YOU" : "PARTNER";
        }
        crewText.text = $"Crew: {online.CrewCount} / {level.teamSize}";
        subtitle.text = $"{level.title}: {CrewShare.Describe(level.teamSize)}  |  {online.Status}";
        startButton.interactable = online.CanConfirm;
        UIKit.SetLabel(startButton, online.MyReady ? "Cancel ready" : "Ready");
        if (shown == null) return;

        bool owned = online.Yours(shown.role);
        bool partner = online.Assigned(shown.role) && !owned;
        addButton.interactable = online.CanChoose(shown.role);
        UIKit.SetLabel(addButton, owned ? "Release character" : "Claim character");
        popupNote.text = partner ? "Your partner plans this character." :
            online.MyReady ? "Cancel ready to change your crew." :
            !addButton.interactable ? $"The crew is shared: {CrewShare.Describe(level.teamSize)}." : "";
    }

    void StartPlanning()
    {
        if (online != null)
        {
            online.ConfirmCrew();
            return;
        }
        Session.SetCrew(crew);
        SceneFlow.ShowLevel(level);
    }

    // ------------------------------------------------------------------ tutorial

    /// <summary>The "Show guide" button: brings the guide back after "Skip tutorial", from its first step.</summary>
    void ShowGuideAgain()
    {
        GuideRunner.SetSkipped(Session, false);
        crew.Clear();
        shown = null;
        popup.SetActive(false);
        Refresh();
        RunTutorialGuide();
    }

    void RunTutorialGuide()
    {
        RectTransform addRect = (RectTransform)addButton.transform;
        GuideRunner.Run(Session, new List<GuideStep>
        {
            GuideStep.Explain(storyBrief, "Rehearse"),
            GuideStep.Tap(practiceBrief,
                          () => UIKit.ScreenRect(cards[CharacterRole.Hacker]),
                          () => popup.activeSelf && shown.role == CharacterRole.Hacker),
            GuideStep.Explain("The Hacker can temporarily switch off a security camera.\n" +
                              "That will help us sneak past it!"),
            GuideStep.Tap("Tap 'Add to crew'.",
                          () => UIKit.ScreenRect(addRect),
                          () => crew.Contains(CharacterRole.Hacker)),
            GuideStep.Tap("Great! Now tap the Sneak.",
                          () => UIKit.ScreenRect(cards[CharacterRole.Sneak]),
                          () => popup.activeSelf && shown.role == CharacterRole.Sneak),
            GuideStep.Explain("The Sneak will collect the practice diamond while the camera is off."),
            GuideStep.Tap("Tap 'Add to crew'.",
                          () => UIKit.ScreenRect(addRect),
                          () => crew.Contains(CharacterRole.Sneak)),
            GuideStep.Explain("The dark characters are locked. You will meet them in later heists."),
            GuideStep.Tap("Your crew is ready! Tap 'Start planning'.",
                          () => UIKit.ScreenRect((RectTransform)startButton.transform),
                          () => false),
        }, Refresh);   // after a skip, Refresh shows the "Show guide" button
    }

    // ------------------------------------------------------------------ building

    void Build(Transform canvas)
    {
        Image bg = UIKit.NewImage("Background", canvas, UIKit.Background);
        UIKit.Stretch(bg.rectTransform);

        Button back = UIKit.NewButton(canvas, online == null ? "< Home" : "< Leave", () =>
        {
            if (online == null) SceneFlow.ShowMainMenu();
            else leaveRoom();
        });
        UIKit.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Edge, -Edge), BackButtonSize);

        if (level.isTutorial)
        {
            showGuideButton = UIKit.NewButton(canvas, "Show guide", ShowGuideAgain);
            UIKit.Place((RectTransform)showGuideButton.transform, Vector2.one, Vector2.one, new Vector2(-Edge, -Edge), ShowGuideButtonSize);
        }

        Text title = UIKit.NewText(canvas, "Choose your crew", TitleFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(title.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, -Edge), TitleSize);

        subtitle = UIKit.NewText(canvas, $"{level.title}: this heist needs {level.teamSize} crew members. Tap a character to see their skills.",
                                 SubtitleFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Place(subtitle.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, SubtitleY), SubtitleSize);

        RectTransform row = UIKit.NewRect("Characters", canvas);
        UIKit.Place(row, UIKit.Middle, UIKit.Middle, new Vector2(0, CardRowY), CardRowSize);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = CardSpacing;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;

        foreach (CharacterInfo info in CharacterCatalog.All) BuildCard(row, info);

        // Bottom bar: crew count and start button.
        crewText = UIKit.NewText(canvas, "", CrewFontSize, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
        UIKit.Place(crewText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(WideEdge, BottomEdge), CrewTextSize);

        startButton = UIKit.NewButton(canvas, "Start planning  >", StartPlanning, UIKit.Green, StartFontSize);
        UIKit.Place((RectTransform)startButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-WideEdge, BottomEdge), StartButtonSize);

        BuildPopup(canvas);
    }

    void BuildCard(Transform parent, CharacterInfo info)
    {
        bool available = level.Allows(info.role);
        Image card = UIKit.NewImage(info.name, parent, available ? UIKit.Card : LockedCardColor);
        RectTransform rt = card.rectTransform;
        cards[info.role] = rt;

        Image portrait = UIKit.NewSprite("Portrait", rt, CharacterCatalog.Portrait(info),
                                         available ? Color.white : LockedPortraitColor);
        UIKit.Place(portrait.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, -CardPortraitTop), CardPortraitSize);

        Text name = UIKit.NewText(rt, available ? info.name : info.name + "\n(locked)", CardNameFontSize, TextAnchor.UpperCenter,
                                  available ? Color.white : UIKit.Muted, FontStyle.Bold);
        UIKit.Place(name.rectTransform, UIKit.BottomCenter, UIKit.BottomCenter, new Vector2(0, CardNameBottom), CardNameSize);

        Image badge = UIKit.NewImage("In crew", rt, UIKit.Green);
        badge.raycastTarget = false;
        UIKit.Place(badge.rectTransform, UIKit.TopCenter, UIKit.Middle, new Vector2(0, -BadgeTop), BadgeSize);
        ownershipLabels[info.role] = UIKit.NewText(badge.rectTransform, "IN CREW", BadgeFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        inCrewBadges[info.role] = badge.gameObject;

        var button = card.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => OpenInfo(info));
    }

    void BuildPopup(Transform canvas)
    {
        // A dark backdrop that closes the window when tapped outside it.
        Image shade = UIKit.NewImage("Info Window", canvas, new Color(0, 0, 0, InfoShade));
        UIKit.Stretch(shade.rectTransform);
        shade.gameObject.AddComponent<Button>().onClick.AddListener(() => popup.SetActive(false));
        popup = shade.gameObject;

        Image panel = UIKit.NewImage("Panel", shade.rectTransform, UIKit.Panel);
        RectTransform prt = panel.rectTransform;
        UIKit.Place(prt, UIKit.Middle, UIKit.Middle, Vector2.zero, InfoSize);
        panel.gameObject.AddComponent<Button>().transition = Selectable.Transition.None; // taps on the panel don't close it

        popupPortrait = UIKit.NewSprite("Portrait", prt, null, Color.white);
        UIKit.Place(popupPortrait.rectTransform, UIKit.MiddleLeft, UIKit.MiddleLeft, InfoPortraitPos, InfoPortraitSize);

        popupName = UIKit.NewText(prt, "", InfoNameFontSize, TextAnchor.UpperLeft, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(popupName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(InfoTextX, InfoNameY), new Vector2(InfoTextWidth, InfoNameHeight));

        popupTagline = UIKit.NewText(prt, "", InfoTaglineFontSize, TextAnchor.UpperLeft, UIKit.Muted, FontStyle.Italic);
        UIKit.Place(popupTagline.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(InfoTextX, InfoTaglineY), new Vector2(InfoTextWidth, InfoLineHeight));

        Text skills = UIKit.NewText(prt, "Skills", InfoSkillsFontSize, TextAnchor.UpperLeft, Color.white, FontStyle.Bold);
        UIKit.Place(skills.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(InfoTextX, InfoSkillsY), new Vector2(InfoTextWidth, InfoLineHeight));

        popupAbilities = UIKit.NewText(prt, "", InfoSkillsFontSize, TextAnchor.UpperLeft, Color.white);
        UIKit.Place(popupAbilities.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(InfoTextX, InfoAbilitiesY), new Vector2(InfoTextWidth, InfoAbilitiesHeight));
        popupAbilities.resizeTextForBestFit = true;   // longer skill lines shrink instead of spilling out
        popupAbilities.resizeTextMinSize = InfoSkillsFontSize / MaxTextShrink;
        popupAbilities.resizeTextMaxSize = InfoSkillsFontSize;
        popupAbilities.verticalOverflow = VerticalWrapMode.Truncate;   // needed for best fit

        popupNote = UIKit.NewText(prt, "", InfoNoteFontSize, TextAnchor.MiddleLeft, InfoNoteColor);
        UIKit.Place(popupNote.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(InfoTextX, InfoNoteY), new Vector2(InfoTextWidth, InfoLineHeight));

        addButton = UIKit.NewButton(prt, "Add to crew", ToggleShown, UIKit.Green, AddFontSize);
        UIKit.Place((RectTransform)addButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(InfoTextX, Edge), AddButtonSize);

        Button close = UIKit.NewButton(prt, "Close", () => popup.SetActive(false));
        UIKit.Place((RectTransform)close.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Edge, Edge), CloseButtonSize);

        popup.SetActive(false);
    }
}
