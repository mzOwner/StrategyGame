using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Strategy.Engine.Graphics;

/// <summary>
/// 2D camera. <see cref="Position"/> is the world point kept at the center of the viewport.
/// </summary>
public sealed class Camera2D
{
    /// <summary>Lowest zoom that still leaves the world readable.</summary>
    public const float MinZoom = 0.25f;

    /// <summary>Highest zoom. Prevents a zero scale from breaking the view matrix.</summary>
    public const float MaxZoom = 4f;

    private float _zoom = 1f;

    /// <summary>Creates a camera fitted to the current back buffer.</summary>
    public Camera2D(Viewport viewport)
    {
        Viewport = viewport;
    }

    /// <summary>Viewport used to center the view. Update this when the window changes size.</summary>
    public Viewport Viewport { get; set; }

    /// <summary>World position at the center of the screen.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Scale applied around the center of the viewport. Values are clamped.</summary>
    public float Zoom
    {
        get => _zoom;
        set => _zoom = Math.Clamp(value, MinZoom, MaxZoom);
    }

    /// <summary>World-to-screen matrix for <see cref="SpriteRenderer"/>.</summary>
    public Matrix View =>
        Matrix.CreateTranslation(-Position.X, -Position.Y, 0f)
        * Matrix.CreateScale(_zoom, _zoom, 1f)
        * Matrix.CreateTranslation(Viewport.Width * 0.5f, Viewport.Height * 0.5f, 0f);

    /// <summary>Moves the camera by a world-space delta.</summary>
    public void Move(Vector2 worldDelta)
    {
        Position += worldDelta;
    }

    /// <summary>Converts a screen point, in pixels, to world space.</summary>
    public Vector2 ScreenToWorld(Vector2 screenPosition)
    {
        return Vector2.Transform(screenPosition, Matrix.Invert(View));
    }

    /// <summary>Converts a world point to screen pixels.</summary>
    public Vector2 WorldToScreen(Vector2 worldPosition)
    {
        return Vector2.Transform(worldPosition, View);
    }
}
