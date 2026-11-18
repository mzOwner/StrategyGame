using Microsoft.Xna.Framework;

namespace Strategy.Engine.Scenes;

/// <summary>
/// A screen the <see cref="SceneManager"/> can load, update, and draw.
/// </summary>
public interface IScene
{
    /// <summary>Name used when logging scene changes.</summary>
    string Name { get; }

    /// <summary>Called when the scene becomes active.</summary>
    void Load(SceneContext context);

    /// <summary>Called before another scene replaces this one, and when the game unloads.</summary>
    void Unload();

    /// <summary>Advances the scene by one frame.</summary>
    void Update(GameTime gameTime);

    /// <summary>Draws the scene. The implementation opens and closes the sprite batch.</summary>
    void Draw(GameTime gameTime);
}
