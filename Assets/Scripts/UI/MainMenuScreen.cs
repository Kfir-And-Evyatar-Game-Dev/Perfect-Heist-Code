using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Home screen: the game title and a card for every heist. Created automatically in the
/// MainMenu scene by ScreenBootstrap.
/// </summary>
public class MainMenuScreen : MonoBehaviour
{
    // Layout, in pixels at the 1920x1080 reference resolution.
    const int StoryFontSize = 30, CreditFontSize = 28, BannerFontSize = 34;
    const float CreditY = 30f, BannerY = 90f;
    static readonly Vector2 CreditSize = new Vector2(1200f, 40f), BannerSize = new Vector2(1700f, 50f);
    const float StoryEdge = 30f;
    static readonly Vector2 StoryButtonSize = new Vector2(180f, 70f);
    const int OnlineFontSize = 28;
    const float OnlineX = 225f;                // right of the Story button
    static readonly Vector2 OnlineButtonSize = new Vector2(250f, 70f);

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

        HeistMenu.BuildTitles(canvas, "PERFECT HEIST", "Plan it.  Run it.  Get away clean.");
        HeistMenu.BuildCards(canvas, LevelInfo.All, ChooseLevel);

        // Plays the opening story again.
        Button story = UIKit.NewButton(canvas, "Story", PlayOpening, UIKit.ButtonColor, StoryFontSize);
        UIKit.Place((RectTransform)story.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(StoryEdge, -StoryEdge), StoryButtonSize);

        Button online = UIKit.NewButton(canvas, "Online co-op", () =>
            new GameObject("Online Heist Room").AddComponent<OnlineHeistRoom>().Open(canvas, Session),
            UIKit.ButtonColor, OnlineFontSize);
        UIKit.Place((RectTransform)online.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(OnlineX, -StoryEdge), OnlineButtonSize);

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
#if !ONLINE_HEIST_BUILD
        else if (!Application.isEditor)
        {
            new GameObject("Account screen").AddComponent<CloudAccountScreen>().Build(canvas);
        }
#endif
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
