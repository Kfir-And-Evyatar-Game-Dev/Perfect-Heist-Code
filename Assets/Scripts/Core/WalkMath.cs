using UnityEngine;

/// <summary>Which way a character's picture shows it facing.</summary>
public enum FacingView { Front, Back, Side }

/// <summary>
/// Pure math for the walking animation, kept apart from Unity objects so it can be unit tested.
/// Directions are in document coordinates: x to the right, y DOWN the map.
/// </summary>
public static class WalkMath
{
    const float AlmostBackwards = 179f, Backwards = 180f;
    const float WalkFrames = 2f;                // frames 1 and 2 take turns

    /// <summary>
    /// The picture to show for a facing direction. Side pictures face right, so
    /// <paramref name="flip"/> is true when the character looks left.
    /// </summary>
    public static FacingView ViewFor(Vector2 facing, out bool flip)
    {
        flip = false;
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
        {
            flip = facing.x < 0f;
            return FacingView.Side;
        }
        return facing.y >= 0f ? FacingView.Front : FacingView.Back;
    }

    /// <summary>
    /// Facing part way (progress 0..1) through a turn from one direction to another,
    /// along the shorter way round. A half turn always goes the same way, so the
    /// guard passes through a side view instead of flipping at once.
    /// </summary>
    public static Vector2 Turn(Vector2 from, Vector2 to, float progress)
    {
        if (from == Vector2.zero || to == Vector2.zero) return to;
        float angle = Vector2.SignedAngle(from, to);
        if (Mathf.Abs(angle) > AlmostBackwards) angle = Backwards; // always turn the same way round
        float a = angle * Mathf.Clamp01(progress) * Mathf.Deg2Rad;
        Vector2 f = from.normalized;
        return new Vector2(f.x * Mathf.Cos(a) - f.y * Mathf.Sin(a), f.x * Mathf.Sin(a) + f.y * Mathf.Cos(a));
    }

    /// <summary>Walking frame: 0 = standing, then 1, 2, 1, 2... while moving.</summary>
    public static int Frame(bool moving, float time, float stepsPerSecond)
    {
        if (!moving) return 0;
        return 1 + (int)Mathf.Repeat(Mathf.Floor(time * stepsPerSecond), WalkFrames);
    }
}
