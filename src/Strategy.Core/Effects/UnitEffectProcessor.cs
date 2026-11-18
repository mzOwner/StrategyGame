using Strategy.Core.Units;

namespace Strategy.Core.Effects;

/// <summary>
/// Applies an <see cref="EffectTick"/> to a unit. The effect system itself does not know health rules.
/// </summary>
public static class UnitEffectProcessor
{
    /// <summary>Applies one resolved payload. Modifiers that are only queried do not change health.</summary>
    public static void Apply(Unit unit, EffectType type, int magnitude)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (magnitude < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(magnitude), magnitude, "Magnitude cannot be negative.");
        }

        switch (type)
        {
            case EffectType.DamageOverTime:
                unit.ApplyDamage(magnitude);
                break;
            case EffectType.Regeneration:
                unit.Heal(magnitude);
                break;
        }
    }

    /// <summary>Heals the unit for regeneration due at the start of the turn.</summary>
    public static EffectTick ApplyTurnStart(Unit unit, EffectSystem effects)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(effects);

        EffectTick tick = effects.OnTurnStart(unit.Id);
        if (tick.Healing > 0)
        {
            unit.Heal(tick.Healing);
        }

        return tick;
    }

    /// <summary>Deals end-of-turn damage, then lets the effect system expire timed effects.</summary>
    public static EffectTick ApplyTurnEnd(Unit unit, EffectSystem effects)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(effects);

        EffectTick tick = effects.OnTurnEnd(unit.Id);
        if (tick.Damage > 0)
        {
            unit.ApplyDamage(tick.Damage);
        }

        return tick;
    }
}
