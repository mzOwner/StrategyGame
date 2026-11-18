using Microsoft.Xna.Framework;

namespace Strategy.Engine.Animation;

/// <summary>Owns named animation players and advances them once per frame.</summary>
public sealed class AnimationManager
{
    private readonly Dictionary<string, AnimationPlayer> _players = new(StringComparer.Ordinal);

    /// <summary>Returns the player for <paramref name="id"/>, creating it on first use.</summary>
    public AnimationPlayer GetOrCreate(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (!_players.TryGetValue(id, out AnimationPlayer? player))
        {
            player = new AnimationPlayer();
            _players[id] = player;
        }

        return player;
    }

    /// <summary>Advances every player.</summary>
    public void Update(GameTime gameTime)
    {
        ArgumentNullException.ThrowIfNull(gameTime);
        float delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (AnimationPlayer player in _players.Values)
        {
            player.Update(delta);
        }
    }
}
