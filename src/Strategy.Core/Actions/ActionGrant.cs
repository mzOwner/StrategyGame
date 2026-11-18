using Strategy.Core.Entities;

namespace Strategy.Core.Actions;

/// <summary>
/// Charges of one action type held by one unit.
/// The match spends and expires grants. Several grants may sit on the same unit.
/// </summary>
public sealed class ActionGrant
{
    internal ActionGrant(EntityId targetId, ActionGrantSpec spec, ActionGrantSource source)
    {
        ArgumentNullException.ThrowIfNull(spec);
        TargetId = targetId;
        Action = spec.Action;
        Charges = spec.Count;
        SurvivesNormalCompletion = spec.SurvivesNormalCompletion;
        Expiration = spec.Expiration;
        Restriction = spec.Restriction;
        Source = source;
    }

    /// <summary>Unit that may spend the charges.</summary>
    public EntityId TargetId { get; }

    /// <summary>What one charge performs.</summary>
    public UnitActionKind Action { get; }

    /// <summary>Charges not yet spent or forfeited.</summary>
    public int Charges { get; private set; }

    /// <summary>True when charges remain usable after normal activation is complete.</summary>
    public bool SurvivesNormalCompletion { get; }

    /// <summary>When unused charges are removed.</summary>
    public ActionExpiration Expiration { get; }

    /// <summary>Extra limits on spending.</summary>
    public ActionRestriction Restriction { get; }

    /// <summary>Normal allowance or the skill that created the grant.</summary>
    public ActionGrantSource Source { get; }

    internal void Consume()
    {
        if (Charges < 1)
        {
            throw new InvalidOperationException("This grant has no charges left.");
        }

        Charges--;
    }

    internal void Forfeit()
    {
        Charges = 0;
    }
}
