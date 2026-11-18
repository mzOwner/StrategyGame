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
    /// <summary>Adds two layers without clamping. The sum can be negative.</summary>
    public static StatVector operator +(StatVector left, StatVector right)
    {
        return new StatVector(
            checked(left.Damage + right.Damage),
            checked(left.Defense + right.Defense),
            checked(left.Accuracy + right.Accuracy),
            checked(left.Evasion + right.Evasion),
            checked(left.Movement + right.Movement),
            checked(left.Critical + right.Critical),
            checked(left.Mental + right.Mental));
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
            StatId.Damage => this with { Damage = checked(Damage + amount) },
            StatId.Defense => this with { Defense = checked(Defense + amount) },
            StatId.Accuracy => this with { Accuracy = checked(Accuracy + amount) },
            StatId.Evasion => this with { Evasion = checked(Evasion + amount) },
            StatId.Movement => this with { Movement = checked(Movement + amount) },
            StatId.Critical => this with { Critical = checked(Critical + amount) },
            StatId.Mental => this with { Mental = checked(Mental + amount) },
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
