using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Strategy.Client.Scenes;
using Strategy.Client.Home;
using Strategy.Engine.Animation;
using Strategy.Engine.Configuration;
using Strategy.Engine.Graphics;
using Strategy.Engine.Input;
using Strategy.Engine.Resources;
using Strategy.Engine.Scenes;

namespace Strategy.Client;

/// <summary>
/// Desktop entry point. Window settings come from Config/engine.json.
/// </summary>
public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly GameConfiguration _configuration;
    private SpriteRenderer? _sprites;
    private InputManager? _input;
    private ResourceManager? _resources;
    private AnimationManager? _animations;
    private Camera2D? _camera;
    private SceneManager? _scenes;
    private VillagePresenter? _village;

    /// <summary>Creates the game and applies the startup window size.</summary>
    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _configuration = LoadConfiguration();

        _graphics.PreferredBackBufferWidth = Math.Clamp(_configuration.WindowWidth, 640, 3840);
        _graphics.PreferredBackBufferHeight = Math.Clamp(_configuration.WindowHeight, 480, 2160);
        _graphics.IsFullScreen = _configuration.IsFullScreen;
        _graphics.HardwareModeSwitch = false;
        IsMouseVisible = _configuration.IsMouseVisible;
    }

    /// <inheritdoc />
    protected override void Initialize()
    {
        Window.Title = string.IsNullOrWhiteSpace(_configuration.Title) ? "Strategy Game" : _configuration.Title;
        Window.AllowUserResizing = _configuration.AllowResize;
        base.Initialize();
        Window.ClientSizeChanged += OnClientSizeChanged;
    }

    /// <inheritdoc />
    protected override void LoadContent()
    {
        _sprites = new SpriteRenderer(GraphicsDevice);
        _input = new InputManager();
        _resources = new ResourceManager(GraphicsDevice);
        _animations = new AnimationManager();
        _camera = new Camera2D(GraphicsDevice.Viewport);

        var context = new SceneContext
        {
            GraphicsDevice = GraphicsDevice,
            Sprites = _sprites,
            Input = _input,
            Resources = _resources,
            Animations = _animations,
            Camera = _camera,
            Configuration = _configuration
        };

        _scenes = new SceneManager(context);
        _village = new VillagePresenter(VillageHome.Open(Path.Combine(AppContext.BaseDirectory, "Data")));
        _scenes.ChangeScene(new VillageScene(_village));
    }

    /// <inheritdoc />
    protected override void Update(GameTime gameTime)
    {
        if (_input is null || _animations is null || _scenes is null)
        {
            base.Update(gameTime);
            return;
        }

        _input.Update();
        if (_input.IsKeyPressed(Keys.Escape))
        {
            if (_scenes.ActiveScene is VillageScene || _village is null)
            {
                Exit();
            }
            else
            {
                _scenes.ChangeScene(new VillageScene(_village));
            }

            base.Update(gameTime);
            return;
        }

        if (_camera is not null)
        {
            _camera.Viewport = GraphicsDevice.Viewport;
        }

        _animations.Update(gameTime);
        _scenes.Update(gameTime);
        if (_scenes.ActiveScene is VillageScene village && village.CampaignRequested && _village is not null)
        {
            _scenes.ChangeScene(new BattlefieldTestScene());
        }

        base.Update(gameTime);
    }

    /// <inheritdoc />
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(_configuration.ReadClearColor());
        _scenes?.Draw(gameTime);
        base.Draw(gameTime);
    }

    /// <inheritdoc />
    protected override void UnloadContent()
    {
        _scenes?.ActiveScene?.Unload();
        _sprites?.Dispose();
        _resources?.Dispose();
        _sprites = null;
        _resources = null;
        base.UnloadContent();
    }

    private void OnClientSizeChanged(object? sender, EventArgs e)
    {
        if (_camera is not null)
        {
            _camera.Viewport = GraphicsDevice.Viewport;
        }
    }

    private static GameConfiguration LoadConfiguration()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Config", "engine.json");
        try
        {
            return GameConfiguration.Load(path);
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            return new GameConfiguration();
        }
    }
}
