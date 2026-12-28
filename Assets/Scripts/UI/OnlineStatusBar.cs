using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The strip under the top bar of an online heist: three cards with the player's own robbers
/// (small portraits), the player's status and the partner's status.
/// </summary>
public sealed class OnlineStatusBar : MonoBehaviour
{
    // Layout, in pixels at the 1920x1080 reference resolution.
    const float BarHeight = 92f;
    const int EdgePadding = 24, CardGapY = 8, CardPadding = 22;
    const float CardSpacing = 18f, ItemSpacing = 14f;
    const int LabelFontSize = 30, StatusFontSize = 32;
    static readonly Vector2 PortraitSize = new Vector2(56f, 68f), AccentSize = new Vector2(8f, 44f);

    HeistCoop coop;
    Text partnerLabel;
    (Text text, Image accent) mine, partners;

    public RectTransform Rect { get; private set; }

    /// <summary>Builds the strip right under the top bar, behind the windows that open over the screen.</summary>
    public static OnlineStatusBar Create(RectTransform topBar, HeistCoop coop)
    {
        Image background = UIKit.NewImage("Online Status", topBar.parent, UIKit.Panel);
        var bar = background.gameObject.AddComponent<OnlineStatusBar>();
        bar.Rect = background.rectTransform;
        bar.Rect.SetSiblingIndex(topBar.GetSiblingIndex() + 1);
        bar.Rect.anchorMin = new Vector2(0f, 1f);
        bar.Rect.anchorMax = Vector2.one;
        bar.Rect.pivot = UIKit.TopCenter;
        bar.Rect.sizeDelta = new Vector2(0f, BarHeight);
        bar.Rect.anchoredPosition = new Vector2(0f, -topBar.rect.height);
        bar.coop = coop;
        bar.Build();
        return bar;
    }

    void Build()
    {
        var row = gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(EdgePadding, EdgePadding, CardGapY, CardGapY);
        row.spacing = CardSpacing;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = true;

        Transform robbers = NewCard("Your robbers", out Image accent);
        accent.color = UIKit.Gold;
        NewLabel(robbers, "Your robbers:");
        foreach (CharacterRole role in coop.MyRoles)
        {
            Image portrait = UIKit.NewSprite(role.ToString(), robbers, CharacterCatalog.Portrait(CharacterCatalog.Get(role)), Color.white);
            SetSize(portrait, PortraitSize);
        }

        Transform own = NewCard("Your status", out mine.accent);
        NewLabel(own, "Your status:");
        mine.text = NewStatus(own);

        Transform other = NewCard("Partner status", out partners.accent);
        partnerLabel = NewLabel(other, "");
        partners.text = NewStatus(other);
        Refresh();
    }

    void Update() => Refresh();

    void Refresh()
    {
        partnerLabel.text = coop.PartnerName + "'s status:";
        Show(mine, coop.MyState);
        Show(partners, coop.PartnerState);
    }

    static void Show((Text text, Image accent) card, HeistCoop.PlayerState state)
    {
        (string label, Color color) = state switch
        {
            HeistCoop.PlayerState.Ready => ("READY", UIKit.Green),
            HeistCoop.PlayerState.InHeist => ("IN THE HEIST", UIKit.Green),
            HeistCoop.PlayerState.Offline => ("OFFLINE", UIKit.Muted),
            _ => ("PLANNING", UIKit.Gold)
        };
        card.text.text = label;
        card.accent.color = color;
    }

    Transform NewCard(string name, out Image accent)
    {
        Image card = UIKit.NewImage(name, transform, UIKit.Card);
        // The same width for all three cards, whatever is written in them.
        card.gameObject.AddComponent<LayoutElement>().preferredWidth = 0f;
        var layout = card.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(CardPadding, CardPadding, 0, 0);
        layout.spacing = ItemSpacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        accent = UIKit.NewImage("Accent", card.transform, UIKit.Muted);
        SetSize(accent, AccentSize);
        return card.transform;
    }

    static Text NewLabel(Transform card, string text)
    {
        Text label = UIKit.NewText(card, text, LabelFontSize, TextAnchor.MiddleLeft, UIKit.Muted);
        label.supportRichText = false;   // a player's name is shown as it is written
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        return label;
    }

    static Text NewStatus(Transform card)
    {
        Text status = UIKit.NewText(card, "", StatusFontSize, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
        status.horizontalOverflow = HorizontalWrapMode.Overflow;
        return status;
    }

    static void SetSize(Image image, Vector2 size)
    {
        var element = image.gameObject.AddComponent<LayoutElement>();
        element.minWidth = element.preferredWidth = size.x;
        element.minHeight = element.preferredHeight = size.y;
    }
}
