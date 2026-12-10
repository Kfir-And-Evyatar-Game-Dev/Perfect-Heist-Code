using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Connects every scene to the session, without placing objects by hand:
/// when a menu scene loads, the matching screen script is created if it's missing,
/// and the screen (or the level's LevelSpawner) is given the HeistSession asset.
/// This is the only place that loads the session; everything else receives it.
/// </summary>
public static class ScreenBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        HeistSession session = LoadSession();
        // Keep the asset (and its runtime values) alive when scenes change.
        session.hideFlags = HideFlags.DontUnloadUnusedAsset;
        session.Clear();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static HeistSession LoadSession() => Resources.Load<HeistSession>(HeistSession.ResourcePath);

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HeistSession session = LoadSession();

        switch (scene.name)
        {
            case SceneFlow.OpeningScene:
                FindOrCreate<OpeningScreen>("Opening Screen").Session = session;
                break;
            case SceneFlow.MainMenuScene:
                FindOrCreate<MainMenuScreen>("Main Menu Screen").Session = session;
                break;
            case SceneFlow.TeamSelectScene:
                FindOrCreate<TeamSelectScreen>("Crew Select Screen").Session = session;
                break;
            case SceneFlow.WinScene:
                FindOrCreate<WinScreen>("Win Screen").Session = session;
                break;
            default:
                LevelSpawner spawner = Object.FindAnyObjectByType<LevelSpawner>();
                if (spawner != null) spawner.Session = session;
                break;
        }
    }

    static T FindOrCreate<T>(string name) where T : Component
    {
        T existing = Object.FindAnyObjectByType<T>();
        return existing != null ? existing : new GameObject(name).AddComponent<T>();
    }
}
