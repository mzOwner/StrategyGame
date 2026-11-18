namespace Strategy.Core.Stats;

/// <summary>
/// Morale of one unit on the battlefield.
/// The effect rank is one of -3, -2, -1, 0, 1, or 2. A unit's morale total may pass either end.
/// Three steps down stuns the unit. Two steps up lets the unit resist debuffs.
/// Each rank changes damage, defense, accuracy, evasion, movement, critical, and mental by a percentage of the base stats.
/// One step is 2 percent, two steps are 5 percent, and three steps down are 8 percent.
/// The percentage rounds to the nearest point, with a tie moving away from zero.
/// A rank other than zero still changes each of those stats by at least one point.
/// </summary>
public readonly record struct MoraleRank
{
    /// <summary>Lowest rank. The unit is stunned and cannot act.</summary>
    public const int Minimum = -3;

    /// <summary>Highest rank. The unit resists debuffs.</summary>
    public const int Maximum = 2;

    /// <summary>Creates a rank. The value must already be on the ladder.</summary>
    public MoraleRank(int value)
    {
        if (value < Minimum || value > Maximum)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Morale rank must be from -3 through 2.");
        }

        Value = value;
    }

    /// <summary>Rank on the ladder.</summary>
    public int Value { get; }

    /// <summary>Signed percentage applied to each shifted stat. Zero leaves the stat unchanged.</summary>
    public int Percent => Value switch
    {
        -3 => -8,
        -2 => -5,
        -1 => -2,
        1 => 2,
        2 => 5,
        _ => 0
    };

    /// <summary>True at three steps down. The unit cannot move, attack, or use a skill.</summary>
    public bool IsStunned => Value == Minimum;

    /// <summary>True at two steps up. Debuffs and damage over time do not affect the unit.</summary>
    public bool ResistsDebuffs => Value == Maximum;

    /// <summary>
    /// Stat change for this rank from <paramref name="baseStats"/>.
    /// Battle calculation passes base stats. Each shifted stat uses its non-negative value, including mental.
    /// </summary>
    public StatVector Shift(StatVector baseStats)
    {
        StatVector basis = baseStats.ClampNonNegative();
        return new StatVector(
            Adjust(basis.Damage),
            Adjust(basis.Defense),
            Adjust(basis.Accuracy),
            Adjust(basis.Evasion),
            Adjust(basis.Movement),
            Adjust(basis.Critical),
            Adjust(basis.Mental));
    }

    /// <summary>Effect rank for a morale total. Totals outside -3 through 2 use the nearest cap.</summary>
    public static MoraleRank FromTotal(int total)
    {
        return new MoraleRank(Math.Clamp(total, Minimum, Maximum));
    }

    /// <summary>
    /// Nearest point for this rank's percentage. A tie moves away from zero.
    /// A non-zero rank changes the stat by at least one point.
    /// </summary>
    private int Adjust(int stat)
    {
        if (Percent == 0)
        {
            return 0;
        }

        int shifted = 0;
        if (stat > 0)
        {
            long denominator = 100;
            long numerator = (long)stat * Percent;
            long half = denominator / 2;
            numerator += numerator >= 0 ? half : -half;
            shifted = (int)(numerator / denominator);
        }

        if (shifted == 0)
        {
            shifted = Percent > 0 ? 1 : -1;
        }

        return shifted;
    }
}
