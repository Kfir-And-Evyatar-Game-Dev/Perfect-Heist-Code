using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lets the player look closer at the map: mouse wheel or pinch to zoom, drag to move.
/// CameraFit applies Zoom and Pan on top of the "whole map" view, so zoom 1 is always
/// the full map. Input arrives from MapTapCatcher, so dragging or scrolling over a
/// panel or button never moves the map.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraPanZoom : MonoBehaviour
{
    const float ZoomTolerance = 1.001f;         // zoom just above 1 still counts as the whole map
    const int PinchFingers = 2;

    [Tooltip("How close the player can zoom in (1 = whole map, 3 = three times closer).")]
    [SerializeField, Min(1f)] float maxZoom = 6f;

    [Tooltip("How much one notch of the mouse wheel zooms.")]
    [SerializeField, Min(1.01f)] float wheelStep = 1.15f;

    [Tooltip("Two fingers closer than this (pixels) don't count as a pinch.")]
    [SerializeField, Min(1f)] float minPinchDistance = 20f;

    /// <summary>1 = whole map; bigger = closer.</summary>
    public float Zoom { get; private set; } = 1f;

    /// <summary>How far the view is moved from the whole-map position, in world units.</summary>
    public Vector2 Pan { get; private set; }

    public bool IsZoomed => Zoom > ZoomTolerance;

    readonly Dictionary<int, Vector2> pointers = new Dictionary<int, Vector2>();
    Camera cam;

    void Awake() => cam = GetComponent<Camera>();

    /// <summary>Back to the whole map (the "Fit map" button).</summary>
    public void ResetView()
    {
        Zoom = 1f;
        Pan = Vector2.zero;
    }

    public void Scroll(Vector2 screenPos, float wheel)
    {
        if (wheel == 0f) return;
        ZoomAround(screenPos, wheel > 0f ? Zoom * wheelStep : Zoom / wheelStep);
    }

    public void BeginDrag(int pointerId, Vector2 startScreenPos) => pointers[pointerId] = startScreenPos;

    public void Drag(int pointerId, Vector2 screenPos)
    {
        if (!pointers.TryGetValue(pointerId, out Vector2 previous)) previous = screenPos;

        if (pointers.Count >= PinchFingers)
        {
            // Pinch: zoom by how much the distance between the two fingers changed.
            Vector2 other = OtherPointer(pointerId);
            float before = Vector2.Distance(previous, other);
            float after = Vector2.Distance(screenPos, other);
            if (before >= minPinchDistance && after >= minPinchDistance)
                ZoomAround((screenPos + other) * Numbers.Half, Zoom * after / before);
        }
        else
        {
            // One finger or the mouse: the map follows the pointer.
            Pan -= (screenPos - previous) * WorldUnitsPerPixel();
        }
        pointers[pointerId] = screenPos;
    }

    public void EndDrag(int pointerId) => pointers.Remove(pointerId);

    /// <summary>Called by CameraFit every frame, so the view never leaves the map.</summary>
    public void KeepInside(Vector2 mapSize, Vector2 visibleSize) =>
        Pan = CameraMath.ClampPan(Pan, mapSize, visibleSize);

    void ZoomAround(Vector2 screenPos, float newZoom)
    {
        newZoom = Mathf.Clamp(newZoom, 1f, maxZoom);
        Vector2 fromCenter = cam.ScreenToWorldPoint(screenPos) - transform.position;
        Pan = CameraMath.PanAfterZoom(Pan, fromCenter, Zoom, newZoom);
        Zoom = newZoom;
    }

    float WorldUnitsPerPixel() => Screen.height > 0 ? Numbers.Twice * cam.orthographicSize / Screen.height : 0f;

    Vector2 OtherPointer(int pointerId)
    {
        foreach (KeyValuePair<int, Vector2> p in pointers)
            if (p.Key != pointerId) return p.Value;
        return Vector2.zero;
    }
}
