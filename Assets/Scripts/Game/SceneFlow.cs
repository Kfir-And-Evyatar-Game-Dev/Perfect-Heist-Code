using UnityEngine.SceneManagement;

/// <summary>The names of the menu scenes and the moves between scenes. Keeps no state.</summary>
public static class SceneFlow
{
    public const string OpeningScene = "Opening";
    public const string MainMenuScene = "MainMenu";
    public const string TeamSelectScene = "TeamSelect";
    public const string WinScene = "Win";

    public static void ShowOpening() => SceneManager.LoadScene(OpeningScene);
    public static void ShowMainMenu() => SceneManager.LoadScene(MainMenuScene);
    public static void ShowTeamSelect() => SceneManager.LoadScene(TeamSelectScene);
    public static void ShowWin() => SceneManager.LoadScene(WinScene);
    public static void ShowLevel(LevelInfo level) => SceneManager.LoadScene(level.sceneName);
}
