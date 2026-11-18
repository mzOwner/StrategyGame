using Microsoft.Xna.Framework;

namespace Strategy.Engine.Graphics;

/// <summary>Draws <see cref="DebugFont"/> glyphs with the white pixel. No sprite font asset is required.</summary>
public static class BitmapText
{
    /// <summary>
    /// Draws text. A newline starts a new line. Scale is in destination pixels per source pixel.
    /// </summary>
    public static void Draw(SpriteRenderer sprites, string text, Vector2 position, Color color, int scale)
    {
        ArgumentNullException.ThrowIfNull(sprites);
        ArgumentNullException.ThrowIfNull(text);

        int pixel = Math.Max(1, scale);
        int glyphWidth = DebugFont.GlyphWidth * pixel;
        int glyphHeight = DebugFont.GlyphHeight * pixel;
        int advance = glyphWidth + pixel;
        float x = position.X;
        float y = position.Y;

        foreach (char character in text)
        {
            if (character == '\n')
            {
                x = position.X;
                y += glyphHeight + pixel;
                continue;
            }

            if (character == '\r')
            {
                continue;
            }

            IReadOnlyList<string> rows = DebugFont.GetRows(character);
            for (int row = 0; row < rows.Count; row++)
            {
                string line = rows[row];
                for (int column = 0; column < line.Length; column++)
                {
                    if (line[column] != '#')
                    {
                        continue;
                    }

                    sprites.DrawRectangle(
                        new Rectangle((int)x + (column * pixel), (int)y + (row * pixel), pixel, pixel),
                        color);
                }
            }

            x += advance;
        }
    }
}
