namespace Strategy.Core.Units;

/// <summary>A unit stat that grows with level. Movement does not. Mental is not defined yet.</summary>
public enum UnitGrowthStat
{
    /// <summary>Maximum health.</summary>
    Health,

    /// <summary>Attack. This is also the unit's damage.</summary>
    Attack,

    /// <summary>Defense.</summary>
    Defense,

    /// <summary>Accuracy.</summary>
    Accuracy,

    /// <summary>Evasion.</summary>
    Evasion,

    /// <summary>Critical.</summary>
    Critical
}

/// <summary>
/// Global growth exponents. One exponent is shared by every unit for that stat.
/// These are the Version 1.0 balancing values.
/// </summary>
public readonly record struct UnitGrowthExponents(
    decimal Health,
    decimal Attack,
    decimal Defense,
    decimal Accuracy,
    decimal Evasion,
    decimal Critical)
{
    /// <summary>Lowest level the growth formula accepts.</summary>
    public const int MinLevel = 1;

    /// <summary>Highest level the growth formula accepts.</summary>
    public const int MaxLevel = 15;

    /// <summary>Exponent for <paramref name="stat"/>.</summary>
    public decimal For(UnitGrowthStat stat)
    {
        return stat switch
        {
            UnitGrowthStat.Health => Health,
            UnitGrowthStat.Attack => Attack,
            UnitGrowthStat.Defense => Defense,
            UnitGrowthStat.Accuracy => Accuracy,
            UnitGrowthStat.Evasion => Evasion,
            UnitGrowthStat.Critical => Critical,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, "Growth stat is not defined.")
        };
    }

    /// <summary>Rejects an exponent that is not a finite number from above 0 through 10.</summary>
    public void Validate()
    {
        Require(Health, nameof(Health));
        Require(Attack, nameof(Attack));
        Require(Defense, nameof(Defense));
        Require(Accuracy, nameof(Accuracy));
        Require(Evasion, nameof(Evasion));
        Require(Critical, nameof(Critical));
    }

    private static void Require(decimal exponent, string name)
    {
        if (exponent <= 0 || exponent > 10)
        {
            throw new ArgumentOutOfRangeException(name, exponent, "Growth exponent must be from above 0 through 10.");
        }
    }
}

/// <summary>Per-unit growth coefficients. Movement has none.</summary>
public readonly record struct UnitGrowthCoefficients(
    decimal Health,
    decimal Attack,
    decimal Defense,
    decimal Accuracy,
    decimal Evasion,
    decimal Critical)
{
    /// <summary>Coefficient for <paramref name="stat"/>.</summary>
    public decimal For(UnitGrowthStat stat)
    {
        return stat switch
        {
            UnitGrowthStat.Health => Health,
            UnitGrowthStat.Attack => Attack,
            UnitGrowthStat.Defense => Defense,
            UnitGrowthStat.Accuracy => Accuracy,
            UnitGrowthStat.Evasion => Evasion,
            UnitGrowthStat.Critical => Critical,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, "Growth stat is not defined.")
        };
    }

    /// <summary>Rejects a coefficient that is not a finite number from 0 through 1.</summary>
    public void Validate()
    {
        Require(Health, nameof(Health));
        Require(Attack, nameof(Attack));
        Require(Defense, nameof(Defense));
        Require(Accuracy, nameof(Accuracy));
        Require(Evasion, nameof(Evasion));
        Require(Critical, nameof(Critical));
    }

    private static void Require(decimal coefficient, string name)
    {
        if (coefficient < 0 || coefficient > 1)
        {
            throw new ArgumentOutOfRangeException(name, coefficient, "Growth coefficient must be from 0 through 1.");
        }
    }
}

/// <summary>
/// Level growth. <c>S(L) = round(B * (1 + G * (L - 1) ^ P))</c>.
/// The result is always calculated from the level-1 base. Only the final value is rounded.
/// A tie rounds away from zero. Movement does not use this formula.
/// </summary>
public static class UnitStatGrowth
{
    /// <summary>Develops one level-1 base by <paramref name="coefficient"/> and <paramref name="exponent"/>.</summary>
    public static int Develop(int baseStat, decimal coefficient, decimal exponent, int level)
    {
        if (level < UnitGrowthExponents.MinLevel || level > UnitGrowthExponents.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(
                nameof(level),
                level,
                $"Growth level must be from {UnitGrowthExponents.MinLevel} through {UnitGrowthExponents.MaxLevel}.");
        }

        if (baseStat < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseStat), baseStat, "Base stat cannot be negative.");
        }

        if (coefficient < 0 || coefficient > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficient), coefficient, "Growth coefficient must be from 0 through 1.");
        }

        if (exponent <= 0 || exponent > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(exponent), exponent, "Growth exponent must be from above 0 through 10.");
        }

        if (level == 1 || coefficient == 0)
        {
            return baseStat;
        }

        double factor = Math.Pow(level - 1, (double)exponent);
        decimal developed = baseStat * (1m + coefficient * (decimal)factor);
        decimal rounded = decimal.Round(developed, 0, MidpointRounding.AwayFromZero);
        if (rounded >= int.MaxValue)
        {
            return int.MaxValue;
        }

        if (rounded <= 0)
        {
            return 0;
        }

        return (int)rounded;
    }
}
