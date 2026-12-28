using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The look shared by the home screen and the online room: the titles at the top and the
/// row of heist cards, so both screens always look the same.
/// </summary>
public static class HeistMenu
{
    // Layout, in pixels at the 1920x1080 reference resolution.
    const int TitleFontSize = 120, TaglineFontSize = 42, ChooseFontSize = 40;
    const float TitleY = -60f, TaglineY = -210f, ChooseY = -310f, CardRowY = -110f;
    const float WideText = 1600f;
    static readonly Vector2 TitleSize = new Vector2(WideText, 150f), LineSize = new Vector2(WideText, 60f);
    static readonly Vector2 CardSize = new Vector2(395f, 460f);
    const float CardSpacing = 40f;

    // Heist cards.
    const float ArtTop = 40f, NameY = -240f, SubtitleY = -305f, BadgeBottom = 26f;
    static readonly Vector2 ArtSize = new Vector2(200f, 180f), NameSize = new Vector2(380f, 60f), SubtitleSize = new Vector2(340f, 80f);
    static readonly Vector2 BadgeSize = new Vector2(320f, 56f);
    const int NameFontSize = 44, SubtitleFontSize = 28, BadgeFontSize = 28;

    public static void BuildTitles(Transform parent, string title, string tagline)
    {
        Text top = UIKit.NewText(parent, title, TitleFontSize, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(top.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, TitleY), TitleSize);

        Text sub = UIKit.NewText(parent, tagline, TaglineFontSize, TextAnchor.MiddleCenter, UIKit.Muted);
        UIKit.Place(sub.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, TaglineY), LineSize);

        Text choose = UIKit.NewText(parent, "Choose a heist", ChooseFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UIKit.Place(choose.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, ChooseY), LineSize);
    }

    /// <summary>A row with one card for every given heist. Returns the cards' buttons in the same order.</summary>
    public static Button[] BuildCards(Transform parent, LevelInfo[] levels, Action<LevelInfo> onChosen)
    {
        RectTransform row = UIKit.NewRect("Heists", parent);
        float width = levels.Length * (CardSize.x + CardSpacing) - CardSpacing;
        UIKit.Place(row, UIKit.Middle, UIKit.Middle, new Vector2(0, CardRowY), new Vector2(width, CardSize.y));
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = CardSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;

        Sprite diamond = Resources.Load<Sprite>("Portraits/Diamond");
        return Array.ConvertAll(levels, level => BuildCard(row, level, diamond, onChosen));
    }

    static Button BuildCard(Transform parent, LevelInfo level, Sprite icon, Action<LevelInfo> onChosen)
    {
        Image card = UIKit.NewImage(level.title, parent, UIKit.Card);
        RectTransform rt = card.rectTransform;

        Image art = UIKit.NewSprite("Icon", rt, icon, Color.white);
        UIKit.Place(art.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, -ArtTop), ArtSize);

        Text name = UIKit.NewText(rt, level.title, NameFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        UIKit.Place(name.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, NameY), NameSize);

        Text sub = UIKit.NewText(rt, level.subtitle, SubtitleFontSize, TextAnchor.UpperCenter, UIKit.Muted);
        UIKit.Place(sub.rectTransform, UIKit.TopCenter, UIKit.TopCenter, new Vector2(0, SubtitleY), SubtitleSize);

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
        button.onClick.AddListener(() => onChosen(level));
        return button;
    }

    static void BuildBadge(RectTransform card, string label, bool done)
    {
        Image background = UIKit.NewImage("Badge", card, done ? UIKit.Green : UIKit.ButtonColor);
        background.raycastTarget = false;
        UIKit.Place(background.rectTransform, UIKit.BottomCenter, UIKit.BottomCenter, new Vector2(0, BadgeBottom), BadgeSize);
        UIKit.NewText(background.rectTransform, label, BadgeFontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
    }
}
