using Microsoft.Xna.Framework;
using Strategy.Engine.Graphics;
using Strategy.Engine.Input;

namespace Strategy.Engine.UI;

/// <summary>Base class for a screen-space control.</summary>
public abstract class UIElement
{
    /// <summary>Screen rectangle occupied by the control.</summary>
    public Rectangle Bounds { get; set; }

    /// <summary>When false, the control is neither updated nor drawn.</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Fill drawn behind the control. Transparent skips the fill.</summary>
    public Color Background { get; set; } = Color.Transparent;

    /// <summary>Padding used by derived controls when placing their content.</summary>
    public int Padding { get; set; }

    /// <summary>True when the screen point lies inside <see cref="Bounds"/>.</summary>
    public bool Contains(Point point)
    {
        return Bounds.Contains(point);
    }

    /// <summary>Per-frame input. The default implementation does nothing.</summary>
    public virtual void Update(InputManager input)
    {
        ArgumentNullException.ThrowIfNull(input);
    }

    /// <summary>Draws the background when it has opacity.</summary>
    public virtual void Draw(SpriteRenderer sprites)
    {
        ArgumentNullException.ThrowIfNull(sprites);
        if (!IsVisible || Background.A == 0)
        {
            return;
        }

        sprites.DrawRectangle(Bounds, Background);
    }
}
