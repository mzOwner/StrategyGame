using Strategy.Core.Stats;

namespace Strategy.Core.Effects;

/// <summary>
/// One effect attached to an entity, including the upgrade rank used to scale it.
/// </summary>
public sealed class AppliedEffect
{
    internal AppliedEffect(EffectDefinition definition, int upgradeRank)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (upgradeRank < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(upgradeRank), upgradeRank, "Upgrade rank cannot be negative.");
        }

        Definition = definition;
        UpgradeRank = upgradeRank;
        RemainingTurns = definition.DurationTurns;
    }

    /// <summary>Definition this instance was created from.</summary>
    public EffectDefinition Definition { get; }

    /// <summary>Upgrade rank passed to scaling. Zero is the base rank.</summary>
    public int UpgradeRank { get; }

    /// <summary>Activations remaining. Permanent effects stay at zero.</summary>
    public int RemainingTurns { get; private set; }

    /// <summary>True when the definition does not expire.</summary>
    public bool IsPermanent => Definition.IsPermanent;

    /// <summary>True after a timed effect has been ticked to zero remaining turns.</summary>
    public bool IsExpired => !IsPermanent && RemainingTurns <= 0;

    /// <summary>Magnitude after upgrade scaling.</summary>
    public int Magnitude => Definition.Scaling.Resolve(Definition.Magnitude, UpgradeRank);

    /// <summary>
    /// Stat modifier after the same upgrade curve. The sign is kept.
    /// Zero when the definition has no stat modifier.
    /// </summary>
    public int ScaledStatAmount
    {
        get
        {
            if (Definition.StatModifier is not StatModifier modifier)
            {
                return 0;
            }

            int scaled = Definition.Scaling.Resolve(Math.Abs(modifier.Amount), UpgradeRank);
            return modifier.Amount < 0 ? -scaled : scaled;
        }
    }

    internal void TickDown()
    {
        if (!IsPermanent && RemainingTurns > 0)
        {
            RemainingTurns--;
        }
    }

    internal void Refresh()
    {
        RemainingTurns = Definition.DurationTurns;
    }
}
