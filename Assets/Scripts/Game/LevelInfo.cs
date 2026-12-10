/// <summary>A heist the player can choose on the home screen.</summary>
public class LevelInfo
{
    public string title;
    public string subtitle;
    public string sceneName;
    public bool isTutorial;
    public int teamSize = 2;
    public CharacterRole[] allowedRoles;

    public static readonly LevelInfo Tutorial = new LevelInfo
    {
        title = "Tutorial",
        subtitle = "Learn to plan your first heist",
        sceneName = "Tutorial",
        isTutorial = true,
        teamSize = 2,
        allowedRoles = new[] { CharacterRole.Hacker, CharacterRole.Sneak },
    };

    /// <summary>The four heists, in the order of the home screen: tutorial, easy, medium, hard.</summary>
    public static readonly LevelInfo[] All =
    {
        Tutorial,
        new LevelInfo { title = "Jewelry Store", subtitle = "Easy / 2 crew", sceneName = "JewelryStore", teamSize = 2 },
        new LevelInfo { title = "Museum", subtitle = "Medium / 3 crew", sceneName = "Museum", teamSize = 3 },
        new LevelInfo { title = "Bank", subtitle = "Hard / 4 crew", sceneName = "Bank", teamSize = 4 },
    };

    public bool Allows(CharacterRole role) => allowedRoles == null || System.Array.IndexOf(allowedRoles, role) >= 0;
}
