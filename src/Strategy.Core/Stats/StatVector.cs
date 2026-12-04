using Strategy.Core.Rules;

namespace Strategy.Core.Stats;

/// <summary>
/// One layer of damage, defense, accuracy, evasion, movement, critical, and mental.
/// Maximum HP and current HP are stored beside this vector, not inside it.
/// </summary>
public readonly record struct StatVector(
    int Damage,
    int Defense,
    int Accuracy,
    int Evasion,
    int Movement,
    int Critical,
    int Mental)
{
    /// <summary>Adds two layers. A component stops at the int limits. The sum can be negative.</summary>
    public static StatVector operator +(StatVector left, StatVector right)
    {
        return new StatVector(
            RuleLimits.SaturatingAdd(left.Damage, right.Damage),
            RuleLimits.SaturatingAdd(left.Defense, right.Defense),
            RuleLimits.SaturatingAdd(left.Accuracy, right.Accuracy),
            RuleLimits.SaturatingAdd(left.Evasion, right.Evasion),
            RuleLimits.SaturatingAdd(left.Movement, right.Movement),
            RuleLimits.SaturatingAdd(left.Critical, right.Critical),
            RuleLimits.SaturatingAdd(left.Mental, right.Mental));
    }

    /// <summary>Returns this layer with <paramref name="amount"/> added to <paramref name="stat"/>.</summary>
    public StatVector Add(StatId stat, int amount)
    {
        if (amount == 0)
        {
            return this;
        }

        return stat switch
        {
            StatId.Damage => this with { Damage = RuleLimits.SaturatingAdd(Damage, amount) },
            StatId.Defense => this with { Defense = RuleLimits.SaturatingAdd(Defense, amount) },
            StatId.Accuracy => this with { Accuracy = RuleLimits.SaturatingAdd(Accuracy, amount) },
            StatId.Evasion => this with { Evasion = RuleLimits.SaturatingAdd(Evasion, amount) },
            StatId.Movement => this with { Movement = RuleLimits.SaturatingAdd(Movement, amount) },
            StatId.Critical => this with { Critical = RuleLimits.SaturatingAdd(Critical, amount) },
            StatId.Mental => this with { Mental = RuleLimits.SaturatingAdd(Mental, amount) },
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, "That stat is not a dynamic battle modifier.")
        };
    }

    /// <summary>Combat and movement read non-negative effective stats. Layers themselves stay signed.</summary>
    public StatVector ClampNonNegative()
    {
        return new StatVector(
            Math.Max(0, Damage),
            Math.Max(0, Defense),
            Math.Max(0, Accuracy),
            Math.Max(0, Evasion),
            Math.Max(0, Movement),
            Math.Max(0, Critical),
            Math.Max(0, Mental));
    }
}
