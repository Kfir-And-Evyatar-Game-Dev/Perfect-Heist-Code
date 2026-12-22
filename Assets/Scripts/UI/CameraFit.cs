using UnityEngine;

/// <summary>
/// Keeps the whole map visible on any screen (phones, tablets, PC). The UI tells it
/// what fraction of the screen is covered at the top and bottom (bars, the timeline
/// window), and the camera zooms and moves so the map fits exactly in the space left.
/// On top of that it applies the player's own zoom and pan (CameraPanZoom), never
/// letting the view leave the map. Changes are smoothed, so opening the timeline
/// window slides the map up.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    const float MinFreeScreen = 0.2f;           // the map always gets at least this part of the screen

    [SerializeField] MapBuilder map;

    [Tooltip("Empty space around the map, in cells.")]
    [SerializeField] float margin = 0f;

    [Tooltip("How fast the camera follows changes (higher = faster).")]
    [SerializeField] float smoothing = 10f;

    [Tooltip("Colour around the map, where the map doesn't fill the screen. Same dark tone as the top bar.")]
    [SerializeField] Color background = new Color(0.10f, 0.11f, 0.15f);

    float topFraction, bottomFraction;
    Camera cam;
    CameraPanZoom panZoom;
    bool snapped;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        EnsurePanZoom();
    }

    /// <summary>
    /// Scenes made before zoom existed don't have it on the camera, so it's added here.
    /// Also called from LateUpdate, because a script hot-reload during Play doesn't run Awake again.
    /// </summary>
    void EnsurePanZoom()
    {
        if (panZoom != null) return;
        panZoom = GetComponent<CameraPanZoom>();
        if (panZoom == null) panZoom = gameObject.AddComponent<CameraPanZoom>();
    }

    /// <summary>Part of the screen height (0..1) hidden by UI at the top and at the bottom.</summary>
    public void SetCovered(float top, float bottom)
    {
        topFraction = Mathf.Clamp01(top);
        bottomFraction = Mathf.Clamp01(bottom);
    }

    void LateUpdate()
    {
        if (map == null) return;
        EnsurePanZoom();

        float free = Mathf.Max(MinFreeScreen, 1f - topFraction - bottomFraction);
        float width = map.Width + margin * Numbers.Twice;
        float height = map.Height + margin * Numbers.Twice;

        // Orthographic size = half the visible height. The map must fit the free strip
        // in height, and the whole screen in width. The player's zoom brings it closer.
        float size = Mathf.Max(height / (Numbers.Twice * free), width / (Numbers.Twice * cam.aspect)) / panZoom.Zoom;

        // Keep the player's pan inside the map, given what's visible at this size.
        var visible = new Vector2(Numbers.Twice * size * cam.aspect, Numbers.Twice * size * free);
        panZoom.KeepInside(new Vector2(width, height), visible);

        // Put the map's centre in the middle of the free strip, then add the pan.
        float freeCenter = bottomFraction + free * Numbers.Half;          // 0 = bottom of screen, 1 = top
        float y = map.Height * Numbers.Half - (freeCenter - Numbers.Half) * Numbers.Twice * size;
        var target = new Vector3(map.Width * Numbers.Half + panZoom.Pan.x, y + panZoom.Pan.y, transform.position.z);

        if (!snapped)
        {
            cam.orthographicSize = size;
            transform.position = target;
            snapped = true;
            return;
        }

        float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, k);
        transform.position = Vector3.Lerp(transform.position, target, k);
    }
}
