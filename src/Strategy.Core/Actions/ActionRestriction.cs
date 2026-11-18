namespace Strategy.Core.Actions;

/// <summary>
/// Extra limits on when a grant's charges may be spent.
/// Movement and attack legality stay in the match commands that spend the charge.
/// </summary>
public readonly record struct ActionRestriction
{
    /// <summary>No extra limit. The charge follows activation and expiration only.</summary>
    public static ActionRestriction None => default;

    /// <summary>True when the charge can be spent only while the target's owner is the active player.</summary>
    public bool RequiresActiveOwner { get; init; }
}
