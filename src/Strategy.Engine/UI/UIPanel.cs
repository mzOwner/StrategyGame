using Microsoft.Xna.Framework;
using Strategy.Engine.Graphics;
using Strategy.Engine.Input;

namespace Strategy.Engine.UI;

/// <summary>A rectangle that owns child controls. Children use screen coordinates.</summary>
public sealed class UIPanel : UIElement
{
    /// <summary>Controls drawn after the panel fill and border.</summary>
    public List<UIElement> Children { get; } = [];

    /// <summary>Border color. Transparent skips the border.</summary>
    public Color Border { get; set; } = Color.Transparent;

    /// <summary>Border thickness in pixels.</summary>
    public int BorderThickness { get; set; } = 1;

    /// <inheritdoc />
    public override void Update(InputManager input)
    {
        base.Update(input);
        if (!IsVisible)
        {
            return;
        }

        for (int index = Children.Count - 1; index >= 0; index--)
        {
            Children[index].Update(input);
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

        if (Border.A > 0)
        {
            sprites.DrawRectangleOutline(Bounds, Border, BorderThickness);
        }

        foreach (UIElement child in Children)
        {
            child.Draw(sprites);
        }
    }
}
