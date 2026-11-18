using System.Text.Json;
using Microsoft.Xna.Framework;
using Strategy.Engine.Graphics;

namespace Strategy.Engine.Configuration;

/// <summary>
/// Desktop window settings. Match rules live in the core library; this type only describes the client window.
/// </summary>
public sealed class GameConfiguration
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>Text shown in the window title bar.</summary>
    public string Title { get; init; } = "Strategy Game";

    /// <summary>Requested back-buffer width, in pixels.</summary>
    public int WindowWidth { get; init; } = 1280;

    /// <summary>Requested back-buffer height, in pixels.</summary>
    public int WindowHeight { get; init; } = 720;

    /// <summary>Starts in fullscreen when true.</summary>
    public bool IsFullScreen { get; init; }

    /// <summary>Draws the operating-system cursor when true.</summary>
    public bool IsMouseVisible { get; init; } = true;

    /// <summary>Lets the player resize the window when true.</summary>
    public bool AllowResize { get; init; } = true;

    /// <summary>Clear color as <c>#RRGGBB</c> or <c>#RRGGBBAA</c>.</summary>
    public string ClearColor { get; init; } = "#1B2430";

    /// <summary>
    /// Loads JSON from <paramref name="path"/>. A missing file returns the defaults.
    /// Invalid JSON throws <see cref="JsonException"/>.
    /// </summary>
    public static GameConfiguration Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
        {
            return new GameConfiguration();
        }

        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<GameConfiguration>(json, SerializerOptions) ?? new GameConfiguration();
    }

    /// <summary>Resolves <see cref="ClearColor"/>. An unreadable value returns a dark slate.</summary>
    public Color ReadClearColor()
    {
        return ColorCodec.ParseOrDefault(ClearColor, new Color(27, 36, 48));
    }
}
