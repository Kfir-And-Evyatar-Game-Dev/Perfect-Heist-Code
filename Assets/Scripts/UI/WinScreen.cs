using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Win screen: shows the values the HeistSession carried over from the level
/// (run time, attempts). Created automatically in the Win scene by ScreenBootstrap.
/// </summary>
public class WinScreen : MonoBehaviour
{
    // Layout, in pixels at the 1920x1080 reference resolution.
    const float DiamondY = -60f, TitleY = -310f, StatsY = -470f, ButtonsY = 80f, ButtonGap = 20f;
    static readonly Vector2 DiamondSize = new Vector2(260f, 230f), TitleSize = new Vector2(1600f, 150f);
    static readonly Vector2 StatsSize = new Vector2(1500f, 300f), ButtonSize = new Vector2(360f, 110f);
    const int TitleFontSize = 120, StatsFontSize = 44, ButtonFontSize = 40, CloudStatusFontSize = 26;
    const float CloudStatusY = 15f;
    static readonly Vector2 CloudStatusSize = new Vector2(1500f, 55f);

    /// <summary>Given by ScreenBootstrap.</summary>
    public HeistSession Session { get; set; }

    Text cloudStatus;
    void Update()
    {
        if (cloudStatus != null) cloudStatus.text = CloudProgress.Status;
    }

    void Start()
    {
        HeistSession session = Session;
        Transform canvas = UIKit.CreateCanvas("Win").transform;

        Image bg = UIKit.NewImage("Background", canvas, UIKit.Background);
        UIKit.Stretch(bg.rectTransform);

        Image diamond = UIKit.NewSprite("Diamond", canvas, Resources.Load<Sprite>("Portraits/Diamond"), Color.white);
        UIKit.Place(diamond.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, DiamondY), DiamondSize);

        Text title = UIKit.NewText(canvas, "HEIST COMPLETE!", TitleFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(title.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, TitleY), TitleSize);

        string level = session.CurrentLevel != null ? session.CurrentLevel.title : "Heist";
        string extra = session.CurrentLevel != null && session.CurrentLevel.isTutorial
            ? "You finished the tutorial - you're ready for real heists!"
            : session.LastRunHadAlarm ? "Noisy getaway - the alarm went off!" : "Clean getaway!";
        Text stats = UIKit.NewText(canvas,
            $"{level}\n{StarText(session)}\nRun time: {session.LastRunTime:0.0} seconds\nAttempts: {Mathf.Max(1, session.Attempts)}\n\n{extra}",
            StatsFontSize, TextAnchor.UpperCenter, Color.white);
        UIKit.Place(stats.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, StatsY), StatsSize);

        if (CloudProgress.Ready)
        {
            cloudStatus = UIKit.NewText(canvas, CloudProgress.Status, CloudStatusFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
            UIKit.Place(cloudStatus.rectTransform, UIKit.BottomCenter, UIKit.BottomCenter, new Vector2(0, CloudStatusY), CloudStatusSize);
            _ = CloudProgress.Flush();
        }

        Button home = UIKit.NewButton(canvas, "Home", SceneFlow.ShowMainMenu, null, ButtonFontSize);
        UIKit.Place((RectTransform)home.transform, UIKit.BottomCenter, new Vector2(1f, 0f), new Vector2(-ButtonGap, ButtonsY), ButtonSize);

        Button again = UIKit.NewButton(canvas, "Play again", PlayAgain, UIKit.Green, ButtonFontSize);
        UIKit.Place((RectTransform)again.transform, UIKit.BottomCenter, new Vector2(0f, 0f), new Vector2(ButtonGap, ButtonsY), ButtonSize);
    }

    /// <summary>The rating as text (the UI font has no star symbol).</summary>
    static string StarText(HeistSession session)
    {
        int stars = StarRating.Stars(Mathf.Max(1, session.Attempts), session.LastRunHadAlarm);
        return $"Rating: {stars} of {StarRating.QuietStars} stars";
    }

    void PlayAgain()
    {
        Session.ChooseLevel(Session.CurrentLevel);
        SceneFlow.ShowTeamSelect();
    }
}
