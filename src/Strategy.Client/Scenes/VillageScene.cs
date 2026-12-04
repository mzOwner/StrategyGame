using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Strategy.Engine.Graphics;
using Strategy.Engine.Scenes;
using Strategy.Engine.Village;

namespace Strategy.Client.Scenes;

/// <summary>
/// Shows the village picture and forwards each click to the board.
/// The scene does not know the village rules.
/// </summary>
public sealed class VillageScene : IScene
{
    private readonly IVillageBoard _board;
    private readonly VillageView _view = new();
    private SceneContext _context = null!;

    /// <summary>Creates the scene over a board. The board decides what a click means.</summary>
    public VillageScene(IVillageBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        _board = board;
    }

    /// <inheritdoc />
    public string Name => "Village";

    /// <summary>True when the board has asked to leave for a campaign.</summary>
    public bool CampaignRequested => _board.CampaignRequested;

    /// <inheritdoc />
    public void Load(SceneContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public void Unload()
    {
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime)
    {
        _view.Layout(_context.GraphicsDevice.Viewport, _board.Screen);
        if (!_context.Input.IsLeftClick)
        {
            return;
        }

        VillageInput input = _view.Pick(_context.Input.MousePosition);
        if (input.Kind != VillageInputKind.None)
        {
            _board.Apply(input);
        }
    }

    /// <inheritdoc />
    public void Draw(GameTime gameTime)
    {
        SpriteRenderer sprites = _context.Sprites;
        _view.Layout(_context.GraphicsDevice.Viewport, _board.Screen);
        sprites.Begin(camera: null);
        _view.Draw(sprites);
        sprites.End();
    }
}
