using Microsoft.Xna.Framework;
using Strategy.Engine.Graphics;

namespace Strategy.Engine.Input;

/// <summary>
/// Turns a screen click into a hex. Zoom and scroll stay inside <see cref="Camera2D.ScreenToWorld"/>,
/// so the same pixel maps to the hex under the cursor at every zoom level.
/// </summary>
public static class HexInteraction
{
    /// <summary>World point under a screen pixel.</summary>
    public static Vector2 ScreenToWorld(Camera2D camera, Point screen)
    {
        ArgumentNullException.ThrowIfNull(camera);
        return camera.ScreenToWorld(new Vector2(screen.X, screen.Y));
    }

    /// <summary>Hex under a screen pixel for a pointy-top layout of the given size.</summary>
    public static HexCoord PickHex(Camera2D camera, Point screen, float hexSize)
    {
        Vector2 world = ScreenToWorld(camera, screen);
        return HexLayout.FromWorld(new HexPoint(world.X, world.Y), hexSize);
    }
}
