using Microsoft.Xna.Framework.Graphics;
using Strategy.Engine.Animation;
using Strategy.Engine.Configuration;
using Strategy.Engine.Graphics;
using Strategy.Engine.Input;
using Strategy.Engine.Resources;

namespace Strategy.Engine.Scenes;

/// <summary>
/// Services a scene is allowed to use. The client composes this once and passes it to every scene.
/// </summary>
public sealed class SceneContext
{
    /// <summary>Back-buffer device.</summary>
    public required GraphicsDevice GraphicsDevice { get; init; }

    /// <summary>Shared sprite renderer.</summary>
    public required SpriteRenderer Sprites { get; init; }

    /// <summary>Shared input state for the current frame.</summary>
    public required InputManager Input { get; init; }

    /// <summary>Procedural textures and optional content loads.</summary>
    public required ResourceManager Resources { get; init; }

    /// <summary>Shared animation clock.</summary>
    public required AnimationManager Animations { get; init; }

    /// <summary>World camera. Scenes may move it.</summary>
    public required Camera2D Camera { get; init; }

    /// <summary>Window settings loaded at startup.</summary>
    public required GameConfiguration Configuration { get; init; }
}
