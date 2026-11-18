using Strategy.Engine.Graphics;
using Strategy.Engine.Input;

namespace Strategy.Engine.UI;

/// <summary>Updates and draws a root control.</summary>
public sealed class UIManager
{
    /// <summary>Root of the screen, or null when the screen has no UI.</summary>
    public UIElement? Root { get; set; }

    /// <summary>Updates the root when one is set.</summary>
    public void Update(InputManager input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Root?.Update(input);
    }

    /// <summary>Draws the root. The sprite batch must already be open in screen space.</summary>
    public void Draw(SpriteRenderer sprites)
    {
        ArgumentNullException.ThrowIfNull(sprites);
        Root?.Draw(sprites);
    }
}
