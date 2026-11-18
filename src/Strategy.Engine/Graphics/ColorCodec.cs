using System.Globalization;
using Microsoft.Xna.Framework;

namespace Strategy.Engine.Graphics;

/// <summary>Parses the HTML hex colors stored in engine configuration.</summary>
public static class ColorCodec
{
    /// <summary>
    /// Parses <c>#RRGGBB</c> or <c>#RRGGBBAA</c>. The leading hash is optional.
    /// </summary>
    public static bool TryParse(string? text, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string value = text.Trim();
        if (value.StartsWith('#'))
        {
            value = value[1..];
        }

        if (value.Length == 6
            && uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
        {
            color = new Color((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));
            return true;
        }

        if (value.Length == 8
            && uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgba))
        {
            color = new Color(
                (byte)((rgba >> 24) & 0xFF),
                (byte)((rgba >> 16) & 0xFF),
                (byte)((rgba >> 8) & 0xFF),
                (byte)(rgba & 0xFF));
            return true;
        }

        return false;
    }

    /// <summary>Parses a hex color, or returns <paramref name="fallback"/> when the text is not a color.</summary>
    public static Color ParseOrDefault(string? text, Color fallback)
    {
        return TryParse(text, out Color color) ? color : fallback;
    }
}
