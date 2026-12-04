using Strategy.Core.Rules;

namespace Strategy.Core.Sessions;

/// <summary>
/// The two sides of a battle. Membership is chosen before the battle starts and does not change.
/// Each seated player belongs to one side. A side holds at most four players.
/// </summary>
public sealed class BattleSides
{
    /// <summary>Sides in one battle.</summary>
    public const int Count = 2;

    /// <summary>Players one side can hold.</summary>
    public const int MaxPlayersPerSide = 4;

    private readonly int[] _sideByPlayer;

    private BattleSides(int[] sideByPlayer)
    {
        _sideByPlayer = sideByPlayer;
    }

    /// <summary>Players seated for this battle.</summary>
    public int PlayerCount => _sideByPlayer.Length;

    /// <summary>Side of a seated player. A side is 0 or 1.</summary>
    public int SideOf(int ownerId)
    {
        if ((uint)ownerId >= (uint)_sideByPlayer.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner is not seated in this battle.");
        }

        return _sideByPlayer[ownerId];
    }

    /// <summary>True when both owners were seated on the same side.</summary>
    public bool SameSide(int leftOwner, int rightOwner)
    {
        return SideOf(leftOwner) == SideOf(rightOwner);
    }

    /// <summary>Seated players on <paramref name="side"/>, in player order.</summary>
    public IReadOnlyList<int> PlayersOn(int side)
    {
        if ((uint)side >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(side), side, "A side is 0 or 1.");
        }

        var players = new List<int>();
        for (int player = 0; player < _sideByPlayer.Length; player++)
        {
            if (_sideByPlayer[player] == side)
            {
                players.Add(player);
            }
        }

        return players;
    }

    /// <summary>
    /// Seats player 0 on side 0. The following players fill side 1 until it holds four, then side 0.
    /// A battle of one player has only side 0. Player 0 and player 1 stand on opposite sides whenever both are seated.
    /// </summary>
    public static BattleSides Split(int playerCount)
    {
        if (playerCount < 1 || playerCount > RuleLimits.MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(
                nameof(playerCount),
                playerCount,
                $"Player count must be from 1 through {RuleLimits.MaxPlayers}.");
        }

        var sides = new int[playerCount];
        int onSideOne = 0;
        for (int player = 1; player < playerCount; player++)
        {
            if (onSideOne < MaxPlayersPerSide)
            {
                sides[player] = 1;
                onSideOne++;
            }
        }

        return new BattleSides(sides);
    }

    /// <summary>
    /// Seats every player from an explicit list. The index is the player and the value is the side, 0 or 1.
    /// More than one player uses both sides. Neither side holds more than four.
    /// </summary>
    public static BattleSides Assign(IReadOnlyList<int> sideByPlayer)
    {
        ArgumentNullException.ThrowIfNull(sideByPlayer);
        if (sideByPlayer.Count < 1 || sideByPlayer.Count > RuleLimits.MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sideByPlayer),
                sideByPlayer.Count,
                $"Player count must be from 1 through {RuleLimits.MaxPlayers}.");
        }

        var sides = new int[sideByPlayer.Count];
        Span<int> counts = stackalloc int[Count];
        for (int player = 0; player < sideByPlayer.Count; player++)
        {
            int side = sideByPlayer[player];
            if ((uint)side >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(sideByPlayer), side, "A side is 0 or 1.");
            }

            sides[player] = side;
            counts[side]++;
            if (counts[side] > MaxPlayersPerSide)
            {
                throw new ArgumentException($"Side {side} has more than {MaxPlayersPerSide} players.", nameof(sideByPlayer));
            }
        }

        if (sideByPlayer.Count > 1 && (counts[0] == 0 || counts[1] == 0))
        {
            throw new ArgumentException("A battle with more than one player uses both sides.", nameof(sideByPlayer));
        }

        return new BattleSides(sides);
    }
}
