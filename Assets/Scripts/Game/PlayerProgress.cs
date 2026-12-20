using UnityEngine;

/// <summary>
/// Progress saved on the device (PlayerPrefs), so it survives closing the game.
/// The only place that reads or writes the saved keys.
/// </summary>
public static class PlayerProgress
{
    const string TutorialCompletedKey = "TutorialCompleted";
    const string OpeningSeenKey = "OpeningSeen";

    public static bool TutorialCompleted
    {
        get => CloudProgress.Ready ? CloudProgress.TutorialCompleted : GetFlag(TutorialCompletedKey);
        set { if (CloudProgress.Ready) { if (value) CloudProgress.CompleteTutorial(); } else SetFlag(TutorialCompletedKey, value); }
    }

    /// <summary>True once the opening story was watched (or skipped).</summary>
    public static bool OpeningSeen
    {
        get => GetFlag(OpeningSeenKey);
        set => SetFlag(OpeningSeenKey, value);
    }

    static bool GetFlag(string key) => PlayerPrefs.GetInt(key, 0) == 1;

    static void SetFlag(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
    }
}
