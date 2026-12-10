using NUnit.Framework;

/// <summary>Unit tests for the star rating rules.</summary>
public class StarRatingTests
{
    [Test]
    public void QuietHeistInFewAttempts_GetsThreeStars() => Assert.AreEqual(3, StarRating.Stars(5, false));

    [Test]
    public void HeistWithAlarm_GetsTwoStars() => Assert.AreEqual(2, StarRating.Stars(1, true));

    [Test]
    public void MoreThanFiveAttempts_GetsOneStar_EvenWhenQuiet() => Assert.AreEqual(1, StarRating.Stars(6, false));
}
