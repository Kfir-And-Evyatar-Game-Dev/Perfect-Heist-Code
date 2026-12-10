/// <summary>
/// The safe the diamond lies in. Like a door, it is open from the time the plan opens it
/// (written by a SafeCommand with the right code, or by cracking it when it has no code).
/// </summary>
public class Safe
{
    const float Never = float.PositiveInfinity;

    public UnityEngine.Vector2Int Cell { get; }
    public string Code { get; }
    public bool NeedsCode => !string.IsNullOrEmpty(Code);

    float openFrom = Never;

    public Safe(UnityEngine.Vector2Int cell, string code)
    {
        Cell = cell;
        Code = code;
    }

    public void ClearOpenings() => openFrom = Never;

    public void OpenAt(float t)
    {
        if (t < openFrom) openFrom = t;
    }

    public bool IsOpenAt(float t) => t >= openFrom;

    /// <summary>True when this code opens the safe (any code does when it has none).</summary>
    public bool Accepts(string code) => !NeedsCode || code == Code;

    public string OpeningsKey() => openFrom.ToString("0.000");
}
