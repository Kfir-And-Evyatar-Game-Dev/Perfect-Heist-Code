using NUnit.Framework;

/// <summary>Unit tests for the opening comic timing and the word-by-word letter (OpeningMath).</summary>
public class OpeningMathTests
{
    const float Tolerance = 1e-5f;

    [Test]
    public void PanelAlpha_FadesInStaysAndFadesOut()
    {
        Assert.AreEqual(0f, OpeningMath.PanelAlpha(0f, 4f, 0.5f), Tolerance);
        Assert.AreEqual(0.5f, OpeningMath.PanelAlpha(0.25f, 4f, 0.5f), Tolerance);
        Assert.AreEqual(1f, OpeningMath.PanelAlpha(2f, 4f, 0.5f), Tolerance);
        Assert.AreEqual(0.5f, OpeningMath.PanelAlpha(3.75f, 4f, 0.5f), Tolerance);
        Assert.AreEqual(0f, OpeningMath.PanelAlpha(5f, 4f, 0.5f), Tolerance);
    }

    [Test]
    public void PanelAlpha_FadeLongerThanHalfThePanel_StillPeaksInTheMiddle()
    {
        Assert.AreEqual(1f, OpeningMath.PanelAlpha(1f, 2f, 5f), Tolerance);
    }

    [Test]
    public void MoveProgress_StartsAtZeroEndsAtOne()
    {
        Assert.AreEqual(0f, OpeningMath.MoveProgress(0f, 4f), Tolerance);
        Assert.AreEqual(0.5f, OpeningMath.MoveProgress(2f, 4f), Tolerance);
        Assert.AreEqual(1f, OpeningMath.MoveProgress(9f, 4f), Tolerance);
    }

    [Test]
    public void CountWords_IgnoresExtraSpacesAndLineBreaks()
    {
        Assert.AreEqual(4, OpeningMath.CountWords("  Follow the\n\nmoney.  — "));
        Assert.AreEqual(0, OpeningMath.CountWords(""));
    }

    [Test]
    public void WordsWritten_GrowsWithTimeAndStopsAtTheEnd()
    {
        const string text = "one two three four";
        Assert.AreEqual(0, OpeningMath.WordsWritten(text, 0.1f, 4f));
        Assert.AreEqual(2, OpeningMath.WordsWritten(text, 0.5f, 4f));
        Assert.AreEqual(4, OpeningMath.WordsWritten(text, 60f, 4f));
    }

    [Test]
    public void WrittenText_ShowsTheFirstWordsAndHidesTheRest()
    {
        string written = OpeningMath.WrittenText("Follow the money.", 2);
        Assert.AreEqual("Follow the<color=#00000000> money.</color>", written);
    }

    [Test]
    public void WrittenText_AllWords_IsThePlainText()
    {
        Assert.AreEqual("Follow the money.", OpeningMath.WrittenText("Follow the money.", 3));
    }

    [Test]
    public void WrittenText_NoWords_HidesEverything()
    {
        Assert.AreEqual("<color=#00000000>Hi there</color>", OpeningMath.WrittenText("Hi there", 0));
    }
}
