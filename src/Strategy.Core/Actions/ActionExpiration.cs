namespace Strategy.Core.Actions;

/// <summary>
/// When unused charges of a grant are removed.
/// Charges that have already been spent are removed immediately.
/// </summary>
public enum ActionExpiration
{
    /// <summary>
    /// Removed when the target's owner begins a later turn.
    /// The turn that created the grant does not remove it.
    /// </summary>
    NextOwnerTurnStart,

    /// <summary>
    /// Removed when the target's owner ends the current window, even if charges remain.
    /// A unit skill's waiting charge uses this, so it does not enter the next window.
    /// </summary>
    CurrentOwnerTurnEnd,

    /// <summary>Kept until every charge is spent, including across later turns.</summary>
    WhenConsumed
}
