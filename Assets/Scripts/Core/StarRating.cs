/// <summary>
/// The star rating of a successful heist (Level_Design.md): three stars for a quiet
/// heist in at most 5 attempts, two with an alarm, one after more than 5 attempts.
/// </summary>
public static class StarRating
{
    public const int MaxAttemptsForFullRating = 5;
    public const int QuietStars = 3, AlarmStars = 2, FallbackStars = 1;

    public static int Stars(int attempts, bool alarm)
    {
        if (attempts > MaxAttemptsForFullRating) return FallbackStars;
        return alarm ? AlarmStars : QuietStars;
    }
}
