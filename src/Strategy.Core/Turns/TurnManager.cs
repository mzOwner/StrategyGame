namespace Strategy.Core.Turns;

/// <summary>
/// Advances a match from turn start, through the action phase, to turn end, then to the next player.
/// The sequence is fully determined by calls to <see cref="TryAdvancePhase"/>.
/// </summary>
public sealed class TurnManager
{
    private readonly int _playerCount;
    private readonly int _maxTurns;

    /// <summary>Creates a match on turn 1, player 0, start phase.</summary>
    public TurnManager(int playerCount, int maxTurns)
    {
        if (playerCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(playerCount), playerCount, "A match needs at least one player.");
        }

        if (maxTurns < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTurns), maxTurns, "A match needs at least one turn.");
        }

        _playerCount = playerCount;
        _maxTurns = maxTurns;
        TurnNumber = 1;
        ActivePlayerIndex = 0;
        Phase = TurnPhase.Start;
    }

    /// <summary>One-based turn counter. It increases after every player has finished the turn.</summary>
    public int TurnNumber { get; private set; }

    /// <summary>Zero-based index of the player whose phase is current.</summary>
    public int ActivePlayerIndex { get; private set; }

    /// <summary>Phase inside the active player's turn.</summary>
    public TurnPhase Phase { get; private set; }

    /// <summary>True once the turn counter has moved past the configured maximum.</summary>
    public bool IsComplete => TurnNumber > _maxTurns;

    /// <summary>
    /// Moves to the next phase. After the last player's end phase, the turn counter increases
    /// and play returns to the first player. Returns false when the match is already complete.
    /// </summary>
    public bool TryAdvancePhase()
    {
        if (IsComplete)
        {
            return false;
        }

        switch (Phase)
        {
            case TurnPhase.Start:
                Phase = TurnPhase.Action;
                break;
            case TurnPhase.Action:
                Phase = TurnPhase.End;
                break;
            case TurnPhase.End:
                Phase = TurnPhase.Start;
                ActivePlayerIndex++;
                if (ActivePlayerIndex >= _playerCount)
                {
                    ActivePlayerIndex = 0;
                    TurnNumber++;
                }

                break;
            default:
                throw new InvalidOperationException($"Unknown turn phase '{Phase}'.");
        }

        return true;
    }
}
