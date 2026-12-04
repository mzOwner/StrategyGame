namespace Strategy.Core.Turns;

/// <summary>
/// Phases inside one side's window. This enum names the phase only.
/// <c>Match</c> applies burn, regeneration, and duration updates when a side leaves End,
/// and then advances to the next side.
/// </summary>
public enum TurnPhase
{
    /// <summary>Upkeep before the active side acts.</summary>
    Start,

    /// <summary>Every player on the active side acts.</summary>
    Action,

    /// <summary>The active side is ending the window. Effects run when this phase is left.</summary>
    End
}
