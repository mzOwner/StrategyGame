using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Strategy.Engine.Resources;

namespace Strategy.Engine.Graphics;

/// <summary>
/// Draws and picks pointy-top hexes. Layout math stays in <see cref="Strategy.Hex.HexLayout"/>;
/// this type only turns that math into textures, lines, and screen positions.
/// </summary>
public sealed class HexRenderer
{
    private readonly Texture2D _fill;
    private readonly Vector2 _origin;

    /// <summary>Creates a fill texture owned by <paramref name="resources"/>.</summary>
    public HexRenderer(ResourceManager resources, float size)
    {
        ArgumentNullException.ThrowIfNull(resources);
        if (size <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "Hex size must be positive.");
        }

        Size = size;
        (_fill, _origin) = CreateFill(resources, size);
    }

    /// <summary>Distance from a hex center to a vertex, in world units.</summary>
    public float Size { get; }

    /// <summary>World center of a hex.</summary>
    public Vector2 Center(HexCoord hex)
    {
        HexPoint point = HexLayout.ToWorld(hex, Size);
        return new Vector2(point.X, point.Y);
    }

    /// <summary>Hex under a world-space point. The caller decides whether that hex belongs to a map.</summary>
    public HexCoord Pick(Vector2 world)
    {
        return HexLayout.FromWorld(new HexPoint(world.X, world.Y), Size);
    }

    /// <summary>Fills one hex. <paramref name="scale"/> is relative to the full hex, so a unit token can sit inside it.</summary>
    public void DrawFill(SpriteRenderer sprites, HexCoord hex, Color color, float scale = 1f)
    {
        ArgumentNullException.ThrowIfNull(sprites);
        sprites.Draw(_fill, Center(hex), null, color, 0f, _origin, scale);
    }

    /// <summary>Strokes the six edges of a hex.</summary>
    public void DrawOutline(SpriteRenderer sprites, HexCoord hex, Color color, float thickness)
    {
        ArgumentNullException.ThrowIfNull(sprites);
        Vector2 center = Center(hex);
        var corners = new Vector2[6];
        for (int index = 0; index < corners.Length; index++)
        {
            HexPoint offset = HexLayout.Corner(Size, index);
            corners[index] = center + new Vector2(offset.X, offset.Y);
        }

        for (int index = 0; index < corners.Length; index++)
        {
            sprites.DrawLine(corners[index], corners[(index + 1) % corners.Length], color, thickness);
        }
    }

    private static (Texture2D Texture, Vector2 Origin) CreateFill(ResourceManager resources, float size)
    {
        int width = Math.Max(1, (int)Math.Ceiling(size * Math.Sqrt(3d)) + 2);
        int height = Math.Max(1, (int)Math.Ceiling(size * 2d) + 2);
        var origin = new Vector2(width / 2f, height / 2f);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float localX = x + 0.5f - origin.X;
                float localY = y + 0.5f - origin.Y;
                HexCoord hex = HexLayout.FromWorld(new HexPoint(localX, localY), size);
                pixels[y * width + x] = hex == default ? Color.White : Color.Transparent;
            }
        }

        Texture2D texture = resources.CreateTexture("pointy-hex-fill", width, height, pixels);
        return (texture, origin);
    }
}
