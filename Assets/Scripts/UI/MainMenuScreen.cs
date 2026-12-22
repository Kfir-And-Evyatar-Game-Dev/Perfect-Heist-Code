using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Home screen: the game title and a card for every heist. Created automatically in the
/// MainMenu scene by ScreenBootstrap.
/// </summary>
public class MainMenuScreen : MonoBehaviour
{
    // Layout, in pixels at the 1920x1080 reference resolution.
    const int TitleFontSize = 120, TaglineFontSize = 42, ChooseFontSize = 40, StoryFontSize = 30, CreditFontSize = 28, BannerFontSize = 34;
    const float TitleY = -60f, TaglineY = -210f, ChooseY = -310f, LevelRowY = -110f, CreditY = 30f, BannerY = 90f;
    const float WideText = 1600f;
    static readonly Vector2 TitleSize = new Vector2(WideText, 150f), LineSize = new Vector2(WideText, 60f);
    static readonly Vector2 LevelRowSize = new Vector2(1700f, 460f), CreditSize = new Vector2(1200f, 40f), BannerSize = new Vector2(1700f, 50f);
    const float LevelSpacing = 40f;
    const float StoryEdge = 30f;
    static readonly Vector2 StoryButtonSize = new Vector2(180f, 70f);

    // Level cards.
    const float ArtTop = 40f, LevelNameY = -240f, LevelSubtitleY = -305f, BadgeBottom = 26f;
    static readonly Vector2 ArtSize = new Vector2(200f, 180f), LevelNameSize = new Vector2(380f, 60f), LevelSubtitleSize = new Vector2(340f, 80f);
    static readonly Vector2 BadgeSize = new Vector2(320f, 56f);
    const int LevelNameFontSize = 44, LevelSubtitleFontSize = 28, BadgeFontSize = 28;

    // Cloud account corner (top right).
    const int CloudStatusFontSize = 25, AccountButtonFontSize = 28;
    const float CornerMargin = 30f, CloudStatusY = -105f;
    static readonly Vector2 CloudStatusSize = new Vector2(750f, 70f);
    static readonly Vector2 SignOutSize = new Vector2(180f, 65f), AccountButtonSize = new Vector2(250f, 65f);
    static readonly Vector2 TopRight = Vector2.one;

    /// <summary>Given by ScreenBootstrap.</summary>
    public HeistSession Session { get; set; }

    Text eventBanner;
    Text cloudStatus;

    void Start() => Build();

    void Build()
    {
        Transform canvas = UIKit.CreateCanvas("Main Menu").transform;

        Image bg = UIKit.NewImage("Background", canvas, UIKit.Background);
        UIKit.Stretch(bg.rectTransform);

        Text title = UIKit.NewText(canvas, "PERFECT HEIST", TitleFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(title.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, TitleY), TitleSize);

        Text sub = UIKit.NewText(canvas, "Plan it.  Run it.  Get away clean.", TaglineFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Place(sub.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, TaglineY), LineSize);

        Text choose = UIKit.NewText(canvas, "Choose a heist", ChooseFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UIKit.Place(choose.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, ChooseY), LineSize);

        RectTransform row = UIKit.NewRect("Heists", canvas);
        UIKit.Place(row, UIKit.Middle, UIKit.Middle, new Vector2(0, LevelRowY), LevelRowSize);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = LevelSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;

        Sprite diamond = Resources.Load<Sprite>("Portraits/Diamond");
        foreach (LevelInfo level in LevelInfo.All)
        {
            BuildCard(row, level, diamond);
        }

        // Plays the opening story again.
        Button story = UIKit.NewButton(canvas, "Story", PlayOpening, UIKit.ButtonColor, StoryFontSize);
        UIKit.Place((RectTransform)story.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(StoryEdge, -StoryEdge), StoryButtonSize);

        Text credit = UIKit.NewText(canvas, "Kfir Nizri & Evyatar Aharon", CreditFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Place(credit.rectTransform, UIKit.BottomCenter, UIKit.BottomCenter, new Vector2(0, CreditY), CreditSize);

        // Live Ops banner: filled in when the live config finishes downloading.
        eventBanner = UIKit.NewText(canvas, "", BannerFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(eventBanner.rectTransform, UIKit.BottomCenter, UIKit.BottomCenter, new Vector2(0, BannerY), BannerSize);
        ShowLiveEvent();
        if (!LiveConfigLoader.IsLoaded) LiveConfigLoader.Loaded += ShowLiveEvent;

        if (CloudProgress.Ready)
        {
            cloudStatus = UIKit.NewText(canvas, "", CloudStatusFontSize, TextAnchor.MiddleRight, UIKit.Muted);
            UIKit.Place(cloudStatus.rectTransform, TopRight, TopRight, new Vector2(-CornerMargin, CloudStatusY), CloudStatusSize);
            Button logout = UIKit.NewButton(canvas, "Sign out", SignOut, UIKit.ButtonColor, AccountButtonFontSize);
            UIKit.Place((RectTransform)logout.transform, TopRight, TopRight, new Vector2(-CornerMargin, -CornerMargin), SignOutSize);
            _ = CloudProgress.Flush();
        }
        else if (!Application.isEditor)
        {
            new GameObject("Account screen").AddComponent<CloudAccountScreen>().Build(canvas);
        }
        else
        {
            Button account = UIKit.NewButton(canvas, "Cloud account", () =>
                new GameObject("Account screen").AddComponent<CloudAccountScreen>().Build(canvas), UIKit.ButtonColor, AccountButtonFontSize);
            UIKit.Place((RectTransform)account.transform, TopRight, TopRight, new Vector2(-CornerMargin, -CornerMargin), AccountButtonSize);
        }
    }

    void Update()
    {
        if (cloudStatus != null) cloudStatus.text = CloudProgress.Username + " | " + CloudProgress.Status;
    }

    bool signingOut;

    async void SignOut()
    {
        if (signingOut) return;
        signingOut = true;
        await CloudProgress.Logout();
        Session?.Clear();   // only this device forgets; the account keeps its progress
        SceneFlow.ShowMainMenu();
    }

    void ShowLiveEvent()
    {
        if (eventBanner == null) return;
        LiveConfig config = LiveConfig.Current;
        eventBanner.text = config.IsEventActive ? $"LIVE EVENT: {config.eventTitle}. {config.eventMessage}" : "";
    }

    void OnDestroy() => LiveConfigLoader.Loaded -= ShowLiveEvent;

    void BuildCard(Transform parent, LevelInfo level, Sprite icon)
    {
        Image card = UIKit.NewImage(level.title, parent, UIKit.Card);
        RectTransform rt = card.rectTransform;

        Image art = UIKit.NewSprite("Icon", rt, icon, Color.white);
        UIKit.Place(art.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, -ArtTop), ArtSize);

        Text name = UIKit.NewText(rt, level.title, LevelNameFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UIKit.Place(name.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, LevelNameY), LevelNameSize);

        Text sub = UIKit.NewText(rt, level.subtitle, LevelSubtitleFontSize, TextAnchor.UpperCenter, UIKit.Muted);
        UIKit.Place(sub.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, LevelSubtitleY), LevelSubtitleSize);

        if (level.isTutorial)
        {
            bool done = PlayerProgress.TutorialCompleted;
            BuildBadge(rt, done ? "COMPLETED" : "START HERE", done);
        }
        else if (CloudProgress.ResultOf(level) is CloudProgress.LevelResult result)
        {
            // What this account reached here before, also after signing out and in again.
            bool won = result.BestStars > 0;
            BuildBadge(rt, won ? $"BEST: {result.BestStars} OF {StarRating.QuietStars} STARS" : $"TRIES: {result.Runs}", won);
        }

        var button = card.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => ChooseLevel(level));
    }

    static void BuildBadge(RectTransform card, string label, bool done)
    {
        Image background = UIKit.NewImage("Badge", card, done ? UIKit.Green : UIKit.ButtonColor);
        background.raycastTarget = false;
        UIKit.Place(background.rectTransform, UIKit.BottomCenter, UIKit.BottomCenter, new Vector2(0, BadgeBottom), BadgeSize);
        UIKit.NewText(background.rectTransform, label, BadgeFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
    }

    void ChooseLevel(LevelInfo level)
    {
        Session.ChooseLevel(level);
        SceneFlow.ShowTeamSelect();
    }

    void PlayOpening()
    {
        Session.ReplayOpening = true;
        SceneFlow.ShowOpening();
    }
}
