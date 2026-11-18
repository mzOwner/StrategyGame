using Microsoft.Xna.Framework;
using Strategy.Engine.Graphics;

namespace Strategy.Engine.UI;

/// <summary>Text drawn with the built-in debug font.</summary>
public sealed class UILabel : UIElement
{
    /// <summary>Text to draw. Newlines are honored.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Glyph color.</summary>
    public Color Foreground { get; set; } = Color.White;

    /// <summary>Source pixels multiplied into screen pixels.</summary>
    public int Scale { get; set; } = 2;

    /// <inheritdoc />
    public override void Draw(SpriteRenderer sprites)
    {
        base.Draw(sprites);
        if (!IsVisible || Text.Length == 0)
        {
            return;
        }

        BitmapText.Draw(
            sprites,
            Text,
            new Vector2(Bounds.X + Padding, Bounds.Y + Padding),
            Foreground,
            Scale);
    }
}
