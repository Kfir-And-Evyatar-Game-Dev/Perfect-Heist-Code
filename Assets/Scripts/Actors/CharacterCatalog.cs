using UnityEngine;

/// <summary>What the crew screen shows about one character.</summary>
public class CharacterInfo
{
    public CharacterRole role;
    public string name;
    public string tagline;
    public string[] abilities;
    /// <summary>Image in Resources/Portraits.</summary>
    public string portrait;
}

/// <summary>The five characters and their abilities (from the formal elements document).</summary>
public static class CharacterCatalog
{
    public static readonly CharacterInfo[] All =
    {
        new CharacterInfo
        {
            role = CharacterRole.Hacker, name = "Hacker", portrait = "Hacker",
            tagline = "Owns every screen in the building.",
            abilities = new[] { "Switches off a security camera for a few seconds, from anywhere on the map." },
        },
        new CharacterInfo
        {
            role = CharacterRole.Burglar, name = "Burglar", portrait = "Burglar",
            tagline = "No lock stays shut for long.",
            abilities = new[] { "Picks locks much faster than anyone else.", "Cracks a safe fast - and can crack a safe that has no code." },
        },
        new CharacterInfo
        {
            role = CharacterRole.Sneak, name = "Sneak", portrait = "Sneak",
            tagline = "Moves like a shadow.",
            abilities = new[] { "The only one who fits through air vents.", "Can climb through a grate once it is unscrewed." },
        },
        new CharacterInfo
        {
            role = CharacterRole.Impostor, name = "Impostor", portrait = "Impostor",
            tagline = "Always looks like she belongs.",
            abilities = new[] { "Walks up to a guard and keeps him talking for a few seconds.", "A guard who is talking to her sees nothing." },
        },
        new CharacterInfo
        {
            role = CharacterRole.Technician, name = "Technician", portrait = "Technician",
            tagline = "Fixes anything. Breaks anything.",
            abilities = new[] { "Switches off a laser barrier for a few seconds.", "The only one who opens service doors and unscrews grates." },
        },
    };

    public static CharacterInfo Get(CharacterRole role) => System.Array.Find(All, c => c.role == role);

    public static Sprite Portrait(CharacterInfo info) => Resources.Load<Sprite>("Portraits/" + info.portrait);
}
