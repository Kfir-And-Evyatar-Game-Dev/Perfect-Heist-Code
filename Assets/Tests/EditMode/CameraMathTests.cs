using NUnit.Framework;
using UnityEngine;

/// <summary>Unit tests for the zoom and pan math of the planning camera (CameraMath).</summary>
public class CameraMathTests
{
    const float Tolerance = 1e-5f;

    static readonly Vector2 Map = new Vector2(19f, 13f);

    [Test]
    public void ClampPan_WholeMapVisible_NoMovementAllowed()
    {
        Vector2 pan = CameraMath.ClampPan(new Vector2(5f, -3f), Map, new Vector2(25f, 13f));
        Assert.AreEqual(Vector2.zero, pan);
    }

    [Test]
    public void ClampPan_InsideTheMap_IsKept()
    {
        // Visible 9x7 of a 19x13 map: the view may move up to 5 cells sideways and 3 up/down.
        Vector2 pan = CameraMath.ClampPan(new Vector2(2f, -1f), Map, new Vector2(9f, 7f));
        Assert.AreEqual(new Vector2(2f, -1f), pan);
    }

    [Test]
    public void ClampPan_PastTheEdge_StopsAtTheEdge()
    {
        Vector2 pan = CameraMath.ClampPan(new Vector2(100f, -100f), Map, new Vector2(9f, 7f));
        Assert.AreEqual(new Vector2(5f, -3f), pan);
    }

    [Test]
    public void ClampPan_MapFitsOnOneAxisOnly_MovesOnTheOtherAxis()
    {
        // Map fits in width (visible 20 wide) but not in height (visible 7 high).
        Vector2 pan = CameraMath.ClampPan(new Vector2(4f, 10f), Map, new Vector2(20f, 7f));
        Assert.AreEqual(new Vector2(0f, 3f), pan);
    }

    [Test]
    public void PanAfterZoom_ZoomingAtTheCentre_DoesNotMove()
    {
        Vector2 pan = CameraMath.PanAfterZoom(new Vector2(1f, 1f), Vector2.zero, 1f, 2f);
        Assert.AreEqual(new Vector2(1f, 1f), pan);
    }

    [Test]
    public void PanAfterZoom_PointUnderTheMouse_StaysInPlace()
    {
        // A point 4 cells right of the centre. Zooming 1x -> 2x halves its distance on screen,
        // so the view must move 2 cells toward it to keep it under the mouse.
        Vector2 pan = CameraMath.PanAfterZoom(Vector2.zero, new Vector2(4f, 0f), 1f, 2f);
        Assert.AreEqual(2f, pan.x, Tolerance);
        Assert.AreEqual(0f, pan.y, Tolerance);

        // After the zoom the point is 4 * (1/2) = 2 cells from the new centre (at x = 2): it's at x = 4 again.
        float pointAfter = pan.x + 4f * (1f / 2f);
        Assert.AreEqual(4f, pointAfter, Tolerance);
    }

    [Test]
    public void PanAfterZoom_ZoomingOut_MovesBack()
    {
        Vector2 zoomedIn = CameraMath.PanAfterZoom(Vector2.zero, new Vector2(4f, 2f), 1f, 2f);
        // The same screen point is now half as far from the centre in world units.
        Vector2 back = CameraMath.PanAfterZoom(zoomedIn, new Vector2(2f, 1f), 2f, 1f);
        Assert.AreEqual(0f, back.x, Tolerance);
        Assert.AreEqual(0f, back.y, Tolerance);
    }

    [Test]
    public void PanAfterZoom_InvalidZoom_KeepsThePan()
    {
        Vector2 pan = CameraMath.PanAfterZoom(new Vector2(1f, 2f), new Vector2(3f, 3f), 1f, 0f);
        Assert.AreEqual(new Vector2(1f, 2f), pan);
    }
}
