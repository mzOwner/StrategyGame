namespace Strategy.Core.Turns;

/// <summary>
/// Advances a match from turn start, through the action phase, to turn end, then to the next side.
/// The sequence is fully determined by calls to <see cref="TryAdvancePhase"/>.
/// </summary>
public sealed class TurnManager
{
    private readonly int _sideCount;
    private readonly int _maxTurns;

    /// <summary>Creates a match on turn 1, side 0, start phase.</summary>
    public TurnManager(int sideCount, int maxTurns)
    {
        if (sideCount < 1 || sideCount > 2)
        {
            throw new ArgumentOutOfRangeException(nameof(sideCount), sideCount, "A match has one or two sides.");
        }

        if (maxTurns < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxTurns), maxTurns, "A match needs at least one turn.");
        }

        _sideCount = sideCount;
        _maxTurns = maxTurns;
        TurnNumber = 1;
        ActiveSide = 0;
        Phase = TurnPhase.Start;
    }

    /// <summary>One-based turn counter. It increases after every side has finished the turn.</summary>
    public int TurnNumber { get; private set; }

    /// <summary>The side whose window is open. A side is 0 or 1.</summary>
    public int ActiveSide { get; private set; }

    /// <summary>Phase inside the active side's window.</summary>
    public TurnPhase Phase { get; private set; }

    /// <summary>Sides this battle alternates. One when only side 0 is seated.</summary>
    public int SideCount => _sideCount;

    /// <summary>True once the turn counter has moved past the configured maximum.</summary>
    public bool IsComplete => TurnNumber > _maxTurns;

    /// <summary>
    /// Moves to the next phase. After the last side's end phase, the turn counter increases
    /// and play returns to side 0. Returns false when the match is already complete.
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
                ActiveSide++;
                if (ActiveSide >= _sideCount)
                {
                    ActiveSide = 0;
                    TurnNumber++;
                }

                break;
            default:
                throw new InvalidOperationException($"Unknown turn phase '{Phase}'.");
        }

        return true;
    }
}
