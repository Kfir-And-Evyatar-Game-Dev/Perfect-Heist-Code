using UnityEngine;

/// <summary>
/// Named numbers for the small bits of geometry used all over the game, so the code says
/// what a number means instead of writing 0.5 or 2 (for example: "half a size" or "both sides").
/// </summary>
public static class Numbers
{
    /// <summary>Half of a size; the middle of a cell or of a rectangle.</summary>
    public const float Half = 0.5f;

    /// <summary>Twice a value: both sides of something, a diameter from a radius, a full height from a half.</summary>
    public const float Twice = 2f;

    /// <summary>A full circle in radians.</summary>
    public const float FullCircle = Twice * Mathf.PI;

    /// <summary>A full turn in degrees.</summary>
    public const float FullTurnDegrees = 360f;

    /// <summary>The diagonal of a unit square: a square turned 45 degrees is this much wider.</summary>
    public static readonly float Sqrt2 = Mathf.Sqrt(Twice);

    /// <summary>The middle of a sprite or a rectangle, as a pivot or an anchor.</summary>
    public static readonly Vector2 Middle = Vector2.one * Half;

    /// <summary>Turns a number in [0, 1] into one in [-1, 1].</summary>
    public static float Signed(float unit) => unit * Twice - 1f;

    /// <summary>Turns a number in [-1, 1] (for example a sine) into one in [0, 1].</summary>
    public static float Unit(float signed) => Half + Half * signed;
}
