using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Strategy.Engine.Graphics;
using Strategy.Engine.Input;

namespace Strategy.Core.Tests.Client;

public class EngineViewTests
{
    [Fact]
    public void Camera_ClampsZoomAndRoundTripsTheViewportCenter()
    {
        var camera = new Camera2D(new Viewport(0, 0, 200, 100));

        camera.Zoom = 10f;
        Assert.Equal(Camera2D.MaxZoom, camera.Zoom);
        camera.Zoom = 0.01f;
        Assert.Equal(Camera2D.MinZoom, camera.Zoom);

        camera.Zoom = 1f;
        Vector2 origin = camera.ScreenToWorld(new Vector2(100f, 50f));
        Assert.Equal(0f, origin.X, precision: 3);
        Assert.Equal(0f, origin.Y, precision: 3);
        Vector2 screen = camera.WorldToScreen(Vector2.Zero);
        Assert.Equal(100f, screen.X, precision: 3);
        Assert.Equal(50f, screen.Y, precision: 3);
    }

    [Fact]
    public void PickHex_UsesTheCameraSoZoomDoesNotMoveTheCenterHex()
    {
        var camera = new Camera2D(new Viewport(0, 0, 200, 100));
        var center = new Point(100, 50);

        Assert.Equal(new HexCoord(0, 0), HexInteraction.PickHex(camera, center, hexSize: 36f));
        camera.Zoom = 2f;
        Assert.Equal(new HexCoord(0, 0), HexInteraction.PickHex(camera, center, hexSize: 36f));
    }
}
