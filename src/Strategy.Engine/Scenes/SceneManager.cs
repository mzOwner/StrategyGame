using Microsoft.Xna.Framework;

namespace Strategy.Engine.Scenes;

/// <summary>Holds the active scene and forwards update and draw calls to it.</summary>
public sealed class SceneManager
{
    private readonly SceneContext _context;

    /// <summary>Creates a manager. The context is shared with every scene it loads.</summary>
    public SceneManager(SceneContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <summary>Scene currently loaded, or null before the first change.</summary>
    public IScene? ActiveScene { get; private set; }

    /// <summary>Unloads the current scene and loads <paramref name="scene"/>.</summary>
    public void ChangeScene(IScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ActiveScene?.Unload();
        scene.Load(_context);
        ActiveScene = scene;
    }

    /// <summary>Updates the active scene.</summary>
    public void Update(GameTime gameTime)
    {
        ActiveScene?.Update(gameTime);
    }

    /// <summary>Draws the active scene.</summary>
    public void Draw(GameTime gameTime)
    {
        ActiveScene?.Draw(gameTime);
    }
}
