using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Strategy.Engine.Graphics;

/// <summary>
/// Sprite batch wrapper. Rectangle helpers draw through a generated white pixel,
/// so the engine can render a scene before any art is imported.
/// </summary>
public sealed class SpriteRenderer : IDisposable
{
    private readonly SpriteBatch _batch;
    private readonly Texture2D _pixel;
    private bool _begun;
    private bool _disposed;

    /// <summary>Creates a renderer and its 1x1 white texture.</summary>
    public SpriteRenderer(GraphicsDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _batch = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>
    /// Starts a batch. Pass a camera to draw in world space, or null to draw in screen pixels.
    /// </summary>
    public void Begin(Camera2D? camera, SpriteSortMode sortMode = SpriteSortMode.Deferred)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_begun)
        {
            throw new InvalidOperationException("SpriteRenderer.Begin was called while a batch is already open.");
        }

        Matrix? transform = camera is null ? null : camera.View;
        _batch.Begin(sortMode, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, transform);
        _begun = true;
    }

    /// <summary>Draws a texture into a destination rectangle.</summary>
    public void Draw(Texture2D texture, Rectangle destination, Rectangle? source, Color color)
    {
        ArgumentNullException.ThrowIfNull(texture);
        EnsureBegun();
        _batch.Draw(texture, destination, source, color);
    }

    /// <summary>Draws a texture at a world or screen position.</summary>
    public void Draw(
        Texture2D texture,
        Vector2 position,
        Rectangle? source,
        Color color,
        float rotation,
        Vector2 origin,
        float scale)
    {
        ArgumentNullException.ThrowIfNull(texture);
        EnsureBegun();
        _batch.Draw(texture, position, source, color, rotation, origin, scale, SpriteEffects.None, 0f);
    }

    /// <summary>Fills a rectangle. The batch must be open.</summary>
    public void DrawRectangle(Rectangle destination, Color color)
    {
        EnsureBegun();
        _batch.Draw(_pixel, destination, color);
    }

    /// <summary>Draws a straight line in the current batch space. The line is centered on its thickness.</summary>
    public void DrawLine(Vector2 start, Vector2 end, Color color, float thickness)
    {
        EnsureBegun();
        Vector2 edge = end - start;
        float length = edge.Length();
        if (length <= 0.001f)
        {
            return;
        }

        float angle = MathF.Atan2(edge.Y, edge.X);
        _batch.Draw(
            _pixel,
            start,
            null,
            color,
            angle,
            new Vector2(0f, 0.5f),
            new Vector2(length, Math.Max(1f, thickness)),
            SpriteEffects.None,
            0f);
    }

    /// <summary>Draws the border of a rectangle.</summary>
    public void DrawRectangleOutline(Rectangle destination, Color color, int thickness = 1)
    {
        int line = Math.Max(1, thickness);
        DrawRectangle(new Rectangle(destination.X, destination.Y, destination.Width, line), color);
        DrawRectangle(new Rectangle(destination.X, destination.Bottom - line, destination.Width, line), color);
        DrawRectangle(new Rectangle(destination.X, destination.Y, line, destination.Height), color);
        DrawRectangle(new Rectangle(destination.Right - line, destination.Y, line, destination.Height), color);
    }

    /// <summary>Submits the open batch.</summary>
    public void End()
    {
        if (!_begun)
        {
            throw new InvalidOperationException("SpriteRenderer.End was called without Begin.");
        }

        _batch.End();
        _begun = false;
    }

    /// <summary>Releases the batch and the generated pixel.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_begun)
        {
            _batch.End();
            _begun = false;
        }

        _batch.Dispose();
        _pixel.Dispose();
        _disposed = true;
    }

    private void EnsureBegun()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_begun)
        {
            throw new InvalidOperationException("Draw was called before SpriteRenderer.Begin.");
        }
    }
}
