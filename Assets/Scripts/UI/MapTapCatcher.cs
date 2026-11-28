using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A transparent full-screen UI layer behind all panels. It receives only the
/// taps/clicks that didn't hit a button or panel, i.e. taps on the map.
/// Drags and the mouse wheel on the map go to CameraPanZoom (move and zoom).
/// Works the same for mouse and touch.
/// </summary>
public class MapTapCatcher : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public PlanningUI ui;
    public CameraPanZoom panZoom;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging) return; // letting go after moving the map is not a tap
        if (ui != null) ui.MapTap(e.position);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (panZoom != null) panZoom.BeginDrag(e.pointerId, e.pressPosition);
    }

    public void OnDrag(PointerEventData e)
    {
        if (panZoom != null) panZoom.Drag(e.pointerId, e.position);
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (panZoom != null) panZoom.EndDrag(e.pointerId);
    }

    public void OnScroll(PointerEventData e)
    {
        if (panZoom != null) panZoom.Scroll(e.position, e.scrollDelta.y);
    }
}
