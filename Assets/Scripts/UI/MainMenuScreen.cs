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
    static readonly Vector2 BadgeSize = new Vector2(260f, 56f);
    const int LevelNameFontSize = 44, LevelSubtitleFontSize = 28, BadgeFontSize = 28;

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
        UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, TitleY), TitleSize);

        Text sub = UIKit.NewText(canvas, "Plan it.  Run it.  Get away clean.", TaglineFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, TaglineY), LineSize);

        Text choose = UIKit.NewText(canvas, "Choose a heist", ChooseFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UIKit.Place(choose.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, ChooseY), LineSize);

        RectTransform row = UIKit.NewRect("Heists", canvas);
        UIKit.Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, LevelRowY), LevelRowSize);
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

        Button online = UIKit.NewButton(canvas, "Museum Online", () =>
            new GameObject("Museum Online Room").AddComponent<MuseumOnlineRoom>().Open(canvas, Session),
            UIKit.ButtonColor, 28);
        UIKit.Place((RectTransform)online.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(225, -StoryEdge), new Vector2(250, 70));

        Text credit = UIKit.NewText(canvas, "Kfir Nizri & Evyatar Aharon", CreditFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Place(credit.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, CreditY), CreditSize);

        // Live Ops banner: filled in when the live config finishes downloading.
        eventBanner = UIKit.NewText(canvas, "", BannerFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(eventBanner.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, BannerY), BannerSize);
        ShowLiveEvent();
        if (!LiveConfigLoader.IsLoaded) LiveConfigLoader.Loaded += ShowLiveEvent;

        if (CloudProgress.Ready)
        {
            cloudStatus = UIKit.NewText(canvas, "", 25, TextAnchor.MiddleRight, UIKit.Muted);
            UIKit.Place(cloudStatus.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -105), new Vector2(750, 70));
            Button logout = UIKit.NewButton(canvas, "Sign out", SignOut, UIKit.ButtonColor, 28);
            UIKit.Place((RectTransform)logout.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(180, 65));
            _ = CloudProgress.Flush();
        }
#if !MUSEUM_ONLINE_PILOT
        else if (!Application.isEditor)
        {
            new GameObject("Account screen").AddComponent<CloudAccountScreen>().Build(canvas);
        }
#endif
        else
        {
            Button account = UIKit.NewButton(canvas, "Cloud account", () =>
                new GameObject("Account screen").AddComponent<CloudAccountScreen>().Build(canvas), UIKit.ButtonColor, 28);
            UIKit.Place((RectTransform)account.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(250, 65));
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
        UIKit.Place(art.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -ArtTop), ArtSize);

        Text name = UIKit.NewText(rt, level.title, LevelNameFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UIKit.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, LevelNameY), LevelNameSize);

        Text sub = UIKit.NewText(rt, level.subtitle, LevelSubtitleFontSize, TextAnchor.UpperCenter, UIKit.Muted);
        UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, LevelSubtitleY), LevelSubtitleSize);

        if (level.isTutorial)
        {
            string badge = PlayerProgress.TutorialCompleted ? "COMPLETED" : "START HERE";
            Image badgeBg = UIKit.NewImage("Tutorial badge", rt, PlayerProgress.TutorialCompleted ? UIKit.Green : UIKit.ButtonColor);
            badgeBg.raycastTarget = false;
            UIKit.Place(badgeBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, BadgeBottom), BadgeSize);
            UIKit.NewText(badgeBg.rectTransform, badge, BadgeFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        }

        var button = card.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => ChooseLevel(level));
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
