using Strategy.Core.Rules;

namespace Strategy.Core.Actions;

/// <summary>
/// Requested charges before they are attached to a unit.
/// Skills carry these. The match turns one into an <see cref="ActionGrant"/> when the skill resolves.
/// </summary>
public sealed class ActionGrantSpec
{
    /// <summary>Creates a grant request. The count is at least one.</summary>
    public ActionGrantSpec(
        UnitActionKind action,
        int count,
        bool survivesNormalCompletion,
        ActionExpiration expiration,
        ActionRestriction restriction = default)
    {
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), action, "Action type is not defined.");
        }

        if (count < 1 || count > RuleLimits.MaxGrantCharges)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, $"A grant needs from 1 through {RuleLimits.MaxGrantCharges} actions.");
        }

        if (!Enum.IsDefined(expiration))
        {
            throw new ArgumentOutOfRangeException(nameof(expiration), expiration, "Expiration is not defined.");
        }

        Action = action;
        Count = count;
        SurvivesNormalCompletion = survivesNormalCompletion;
        Expiration = expiration;
        Restriction = restriction;
    }

    /// <summary>Movement or attack.</summary>
    public UnitActionKind Action { get; }

    /// <summary>Charges created by this request.</summary>
    public int Count { get; }

    /// <summary>
    /// True when leftover charges can still be spent after the target's normal activation is complete.
    /// False charges are forfeited at that moment, and a grant created afterward is not usable.
    /// </summary>
    public bool SurvivesNormalCompletion { get; }

    /// <summary>When unused charges leave play.</summary>
    public ActionExpiration Expiration { get; }

    /// <summary>Extra limits on spending the charges.</summary>
    public ActionRestriction Restriction { get; }
}
