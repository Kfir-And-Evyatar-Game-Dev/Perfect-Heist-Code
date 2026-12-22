using UnityEngine;

/// <summary>
/// Pure timing math for the opening comic, kept apart from Unity objects so it can be unit tested.
/// </summary>
public static class OpeningMath
{
    /// <summary>
    /// Opacity of a panel at a moment of its life: fades in over <paramref name="fade"/> seconds,
    /// stays, then fades out over the last <paramref name="fade"/> seconds.
    /// </summary>
    public static float PanelAlpha(float elapsed, float duration, float fade)
    {
        if (elapsed < 0f || elapsed > duration) return 0f;
        if (fade <= 0f) return 1f;
        float f = Mathf.Min(fade, duration * Numbers.Half);
        return Mathf.Clamp01(Mathf.Min(elapsed / f, (duration - elapsed) / f));
    }

    /// <summary>Smooth 0..1 progress of the slow camera move over a panel (eases in and out).</summary>
    public static float MoveProgress(float elapsed, float duration)
    {
        if (duration <= 0f) return 1f;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
    }

    /// <summary>Number of words of <paramref name="text"/> written after <paramref name="elapsed"/> seconds.</summary>
    public static int WordsWritten(string text, float elapsed, float wordsPerSecond)
    {
        int total = CountWords(text);
        if (wordsPerSecond <= 0f) return total;
        return Mathf.Clamp(Mathf.FloorToInt(elapsed * wordsPerSecond), 0, total);
    }

    public static int CountWords(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int count = 0;
        bool inWord = false;
        foreach (char c in text)
        {
            bool space = char.IsWhiteSpace(c);
            if (!space && !inWord) count++;
            inWord = !space;
        }
        return count;
    }

    /// <summary>
    /// Length of the start of <paramref name="text"/> that holds its first <paramref name="words"/> words
    /// (line breaks and spaces after the last word are left out).
    /// </summary>
    public static int VisibleLength(string text, int words)
    {
        if (string.IsNullOrEmpty(text) || words <= 0) return 0;
        int seen = 0;
        bool inWord = false;
        for (int i = 0; i < text.Length; i++)
        {
            bool space = char.IsWhiteSpace(text[i]);
            if (space && inWord && seen == words) return i;
            if (!space && !inWord) seen++;
            inWord = !space;
        }
        return text.Length;
    }

    /// <summary>
    /// The letter as rich text: the written part in ink, the rest invisible. The hidden part
    /// still takes its place, so the lines don't jump around while the letter is being written.
    /// </summary>
    public static string WrittenText(string text, int words)
    {
        int shown = VisibleLength(text, words);
        if (shown >= text.Length) return text;
        return text.Substring(0, shown) + "<color=#00000000>" + text.Substring(shown) + "</color>";
    }
}
