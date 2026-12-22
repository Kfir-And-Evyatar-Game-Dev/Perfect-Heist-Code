using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The window that opens when a crew member is told to open a coded safe. It lists the
/// clues the crew has read on the way (the others show only where they are), and has a
/// keypad for the code. "Done" adds the command with that code to the plan, right or wrong;
/// a wrong code sets off the alarm during the run. "Cancel" adds nothing to the plan.
/// </summary>
internal sealed class SafeCodePanel
{
    // Layout, in pixels at the 1920x1080 reference resolution.
    const float Shade = 0.7f;
    static readonly Vector2 BoxSize = new Vector2(1200f, 860f);
    static readonly Vector2 TitlePos = new Vector2(0f, -30f), TitleSize = new Vector2(1100f, 70f);
    static readonly Vector2 CluesPos = new Vector2(0f, -110f), CluesSize = new Vector2(1100f, 250f);
    static readonly Vector2 CodePos = new Vector2(0f, -380f), CodeSize = new Vector2(500f, 90f);
    static readonly Vector2 KeypadPos = new Vector2(0f, -490f), KeySize = new Vector2(100f, 80f);
    const float KeyGap = 12f;
    static readonly Vector2 DoneSize = new Vector2(260f, 90f), CancelSize = new Vector2(260f, 90f);
    const float BottomButtonsY = 40f, BottomButtonsX = 200f;
    const int TitleFont = 46, ClueFont = 30, CodeFont = 64, KeyFont = 40, ButtonFont = 34;
    const int CodeLength = 4;
    const int KeypadColumns = 3;
    static readonly Color FoundColor = Color.white;
    static readonly Color HiddenColor = new Color(0.62f, 0.65f, 0.72f);
    static readonly Color CodeBack = new Color(0.05f, 0.05f, 0.07f);

    readonly GameObject root;
    readonly Text title, clues, code;
    string typed = "";
    Action<string> onDone;

    public bool IsOpen => root.activeSelf;

    public SafeCodePanel(Transform canvas)
    {
        Image shade = UIKit.NewImage("Safe Code", canvas, new Color(0, 0, 0, Shade));
        UIKit.Stretch(shade.rectTransform);
        root = shade.gameObject;

        Image box = UIKit.NewImage("Box", shade.rectTransform, UIKit.Panel);
        UIKit.Place(box.rectTransform, UIKit.Middle, UIKit.Middle, Vector2.zero, BoxSize);
        RectTransform b = box.rectTransform;

        title = UIKit.NewText(b, "", TitleFont, TextAnchor.UpperCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Place(title.rectTransform, UIKit.TopCenter, UIKit.TopCenter, TitlePos, TitleSize);

        clues = UIKit.NewText(b, "", ClueFont, TextAnchor.UpperLeft, Color.white);
        clues.supportRichText = true;
        UIKit.Place(clues.rectTransform, UIKit.TopCenter, UIKit.TopCenter, CluesPos, CluesSize);

        Image codeBack = UIKit.NewImage("Code", b, CodeBack);
        UIKit.Place(codeBack.rectTransform, UIKit.TopCenter, UIKit.TopCenter, CodePos, CodeSize);
        code = UIKit.NewText(codeBack.rectTransform, "", CodeFont, TextAnchor.MiddleCenter, UIKit.Gold, FontStyle.Bold);
        UIKit.Stretch(code.rectTransform);

        // Keypad: 1-9 on three rows, then Clear, 0 and Back.
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "<" };
        for (int i = 0; i < keys.Length; i++)
        {
            string k = keys[i];
            int row = i / KeypadColumns, col = i % KeypadColumns;
            Button key = UIKit.NewButton(b, k, () => Press(k), null, KeyFont);
            var pos = new Vector2(KeypadPos.x + (col - 1) * (KeySize.x + KeyGap), KeypadPos.y - row * (KeySize.y + KeyGap));
            UIKit.Place((RectTransform)key.transform, UIKit.TopCenter, UIKit.TopCenter, pos, KeySize);
        }

        Button cancel = UIKit.NewButton(b, "Cancel", Close, null, ButtonFont);
        UIKit.Place((RectTransform)cancel.transform, Vector2.zero, Vector2.zero, new Vector2(BottomButtonsX - CancelSize.x * Numbers.Half, BottomButtonsY), CancelSize);
        Button done = UIKit.NewButton(b, "DONE", Done, UIKit.Green, ButtonFont);
        UIKit.Place((RectTransform)done.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-BottomButtonsX + DoneSize.x * Numbers.Half, BottomButtonsY), DoneSize);

        root.SetActive(false);
    }

    /// <summary>Opens the window. <paramref name="clueLines"/>: one line per clue, found or not.</summary>
    public void Show(string who, List<(SafeClue clue, bool found, string note)> clueLines, Action<string> done)
    {
        onDone = done;
        typed = "";
        title.text = $"{who} at the safe: type the code";

        var sb = new System.Text.StringBuilder();
        if (clueLines.Count == 0) sb.Append("No clues in this level.");
        foreach (var (clue, found, note) in clueLines)
        {
            string grey = ColorUtility.ToHtmlStringRGB(HiddenColor);
            if (found) sb.Append($"• {clue.text}  <color=#{grey}>({note})</color>\n");
            else sb.Append($"<color=#{grey}>• ???  ({note})</color>\n");
        }
        clues.text = sb.ToString();
        clues.color = FoundColor;
        RefreshCode();
        root.SetActive(true);
        root.transform.SetAsLastSibling();
    }

    void Press(string key)
    {
        if (key == "C") typed = "";
        else if (key == "<") typed = typed.Length > 0 ? typed.Substring(0, typed.Length - 1) : "";
        else if (typed.Length < CodeLength) typed += key;
        RefreshCode();
    }

    void RefreshCode() => code.text = typed.PadRight(CodeLength, '_');

    void Done()
    {
        if (typed.Length < CodeLength) return; // a code has four digits
        root.SetActive(false);
        onDone?.Invoke(typed);
    }

    void Close() => root.SetActive(false);
}
