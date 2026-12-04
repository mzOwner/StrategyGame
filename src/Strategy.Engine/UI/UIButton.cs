using Microsoft.Xna.Framework;
using Strategy.Engine.Graphics;
using Strategy.Engine.Input;

namespace Strategy.Engine.UI;

/// <summary>A labeled rectangle that runs <see cref="Click"/> on a left click inside its bounds.</summary>
public sealed class UIButton : UIElement
{
    /// <summary>Label drawn inside the button.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Label color.</summary>
    public Color Foreground { get; set; } = Color.White;

    /// <summary>Source pixels multiplied into screen pixels.</summary>
    public int Scale { get; set; } = 2;

    /// <summary>Border drawn around the button. Transparent skips it.</summary>
    public Color Border { get; set; } = Color.White;

    /// <summary>Border used while the pointer is inside the button.</summary>
    public Color HoverBorder { get; set; } = Color.White;

    /// <summary>Runs when the left button goes down inside <see cref="UIElement.Bounds"/>.</summary>
    public Action? Click { get; set; }

    private bool _hover;

    /// <inheritdoc />
    public override void Update(InputManager input)
    {
        ArgumentNullException.ThrowIfNull(input);
        _hover = IsVisible && Contains(input.MousePosition);
        if (!IsVisible || Click is null)
        {
            return;
        }

        if (input.IsLeftClick && _hover)
        {
            Click();
        }
    }

    /// <inheritdoc />
    public override void Draw(SpriteRenderer sprites)
    {
        base.Draw(sprites);
        if (!IsVisible)
        {
            return;
        }

        Color border = _hover ? HoverBorder : Border;
        if (border.A > 0)
        {
            sprites.DrawRectangleOutline(Bounds, border, 1);
        }

        if (Text.Length == 0)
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
