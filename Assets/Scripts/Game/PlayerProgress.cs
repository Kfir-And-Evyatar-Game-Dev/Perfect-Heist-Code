using UnityEngine;

/// <summary>
/// Progress of the player: in the signed-in account (Unity Cloud Save) when there is one,
/// otherwise on the device (PlayerPrefs). The only place that reads or writes the saved keys.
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

    /// <summary>True once the opening story was watched (or skipped), for each account apart.</summary>
    public static bool OpeningSeen
    {
        get => CloudProgress.Ready ? CloudProgress.OpeningSeen : GetFlag(OpeningSeenKey);
        set { if (CloudProgress.Ready) { if (value) CloudProgress.SeeOpening(); } else SetFlag(OpeningSeenKey, value); }
    }

    /// <summary>
    /// In a build the player must sign in first (the menu shows the account screen), so the
    /// opening story waits until then and plays once for each account.
    /// </summary>
    public static bool WaitingForSignIn => !CloudProgress.Ready && !Application.isEditor;

    static bool GetFlag(string key) => PlayerPrefs.GetInt(key, 0) == 1;

    static void SetFlag(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
    }
}
