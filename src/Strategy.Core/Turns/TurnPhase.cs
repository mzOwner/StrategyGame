namespace Strategy.Core.Turns;

/// <summary>
/// Phases inside one player's turn. This enum names the phase only.
/// <c>Match</c> applies burn, regeneration, and duration updates when a player leaves End,
/// and then advances to the next player.
/// </summary>
public enum TurnPhase
{
    /// <summary>Upkeep before the active player acts.</summary>
    Start,

    /// <summary>The active player acts.</summary>
    Action,

    /// <summary>The active player is ending the turn. Effects run when this phase is left.</summary>
    End
}
