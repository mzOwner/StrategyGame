using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Strategy.Engine.Resources;

/// <summary>Creates procedural textures and owns them.</summary>
public sealed class ResourceManager : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly Dictionary<string, Texture2D> _owned = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    /// <summary>Creates a manager for textures owned by this object.</summary>
    public ResourceManager(GraphicsDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _device = device;
    }

    /// <summary>
    /// Creates a texture and takes ownership of it. Replacing an existing name disposes the previous texture.
    /// </summary>
    public Texture2D CreateTexture(string name, int width, int height, Color[] pixels)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(pixels);
        if (width < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Width must be at least 1.");
        }

        if (height < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Height must be at least 1.");
        }

        if (pixels.Length != width * height)
        {
            throw new ArgumentException("Pixel count must equal width times height.", nameof(pixels));
        }

        if (_owned.TryGetValue(name, out Texture2D? existing))
        {
            existing.Dispose();
            _owned.Remove(name);
        }

        var texture = new Texture2D(_device, width, height);
        texture.SetData(pixels);
        _owned[name] = texture;
        return texture;
    }

    /// <summary>Disposes procedural textures.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        foreach (Texture2D texture in _owned.Values)
        {
            texture.Dispose();
        }

        _owned.Clear();
        _disposed = true;
    }
}
