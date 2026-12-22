using UnityEngine;

/// <summary>
/// The math behind zooming and moving the planning camera, kept apart from any scene
/// object so it can be unit-tested. Sizes and offsets are in world units (1 unit = 1 map cell).
/// </summary>
public static class CameraMath
{
    /// <summary>
    /// Keeps the view's offset from the "whole map" position inside the map: the view can move
    /// only as far as the map is bigger than what's visible. On an axis where the map fits, the offset is 0.
    /// </summary>
    public static Vector2 ClampPan(Vector2 pan, Vector2 mapSize, Vector2 visibleSize)
    {
        Vector2 max = Vector2.Max(Vector2.zero, (mapSize - visibleSize) * Numbers.Half);
        return new Vector2(Mathf.Clamp(pan.x, -max.x, max.x), Mathf.Clamp(pan.y, -max.y, max.y));
    }

    /// <summary>
    /// The offset after zooming from oldZoom to newZoom around a point, so the point under the
    /// mouse or between the fingers stays where it is. pointFromCenter = that point minus the view centre.
    /// </summary>
    public static Vector2 PanAfterZoom(Vector2 pan, Vector2 pointFromCenter, float oldZoom, float newZoom)
    {
        if (oldZoom <= 0f || newZoom <= 0f) return pan;
        return pan + pointFromCenter * (1f - oldZoom / newZoom);
    }
}
