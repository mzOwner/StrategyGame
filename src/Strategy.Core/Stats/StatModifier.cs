using Strategy.Core.Maps;
using Strategy.Core.Rules;

namespace Strategy.Core.Stats;

/// <summary>
/// Signed stat change carried by an effect. The amount is not written back onto the unit.
/// A required terrain makes the change conditional. Maximum HP is consumed only at battle initialization.
/// </summary>
public readonly record struct StatModifier
{
    /// <summary>Creates a modifier. The stat must be a defined <see cref="StatId"/>.</summary>
    public StatModifier(StatId stat, int amount)
    {
        if (!Enum.IsDefined(stat))
        {
            throw new ArgumentOutOfRangeException(nameof(stat), stat, "Stat is not defined.");
        }

        if (amount < -RuleLimits.MaxStat || amount > RuleLimits.MaxStat)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, $"Stat amount must be from -{RuleLimits.MaxStat} through {RuleLimits.MaxStat}.");
        }

        Stat = stat;
        Amount = amount;
    }

    /// <summary>Stat this modifier changes.</summary>
    public StatId Stat { get; }

    /// <summary>Signed amount added while the effect applies. Positive is a buff. Negative is a debuff.</summary>
    public int Amount { get; }

    /// <summary>Bucket for this modifier. Unspecified follows the effect type.</summary>
    public ModifierLayer Layer { get; init; }

    /// <summary>Occupied terrain required for the modifier to apply. Null applies on every terrain.</summary>
    public TerrainType? RequiresTerrain { get; init; }

    /// <summary>True when no terrain is required or the unit occupies the required terrain.</summary>
    public bool Applies(TerrainType? occupied)
    {
        return RequiresTerrain is not TerrainType required || occupied == required;
    }

    /// <summary>Rejects an undefined layer or terrain. Called when the modifier is attached to an effect.</summary>
    public void Validate()
    {
        if (Layer != ModifierLayer.Unspecified && !Enum.IsDefined(Layer))
        {
            throw new ArgumentOutOfRangeException(nameof(Layer), Layer, "Modifier layer is not defined.");
        }

        if (RequiresTerrain is TerrainType terrain && !Enum.IsDefined(terrain))
        {
            throw new ArgumentOutOfRangeException(nameof(RequiresTerrain), terrain, "Terrain type is not defined.");
        }
    }
}
