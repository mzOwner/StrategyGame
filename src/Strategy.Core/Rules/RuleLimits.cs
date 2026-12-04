namespace Strategy.Core.Rules;

/// <summary>
/// Upper bounds for authored rules, maps, and stats.
/// One exchange stays inside a 32-bit int. A total across many units stops at <see cref="int.MaxValue"/>.
/// </summary>
public static class RuleLimits
{
    /// <summary>Players a match will seat.</summary>
    public const int MaxPlayers = 8;

    /// <summary>Hit points on one unit, item, or general.</summary>
    public const int MaxHealth = 99999;

    /// <summary>One combat, movement, or accuracy stat, including a bonus.</summary>
    public const int MaxStat = 9999;

    /// <summary>Owner level and general level.</summary>
    public const int MaxLevel = 999;

    /// <summary>Movement points to enter one hex. A mountain uses this cost.</summary>
    public const int MaxMovementCost = 999;

    /// <summary>Effect magnitude and the amount added per upgrade rank.</summary>
    public const int MaxMagnitude = 999;

    /// <summary>Upgrade ranks applied to one effect.</summary>
    public const int MaxUpgradeRank = 20;

    /// <summary>Absolute morale steps one effect may add.</summary>
    public const int MaxMoraleBonus = 99;

    /// <summary>Percent of a normal attack a charged skill may deal.</summary>
    public const int MaxAttackPercent = 999;

    /// <summary>Skill power, or resource stored on a unit.</summary>
    public const int MaxSkillPower = 9999;

    /// <summary>Hexes of range, and the longest side of a map.</summary>
    public const int MaxRange = 64;

    /// <summary>Columns in an authored map.</summary>
    public const int MaxMapColumns = 64;

    /// <summary>Rows in an authored map.</summary>
    public const int MaxMapRows = 64;

    /// <summary>Charges in one grant, or action charges a skill may spend.</summary>
    public const int MaxGrantCharges = 99;

    /// <summary>Flat terrain bonus applied inside a combat curve.</summary>
    public const int MaxTerrainBonus = 9999;

    /// <summary>Adds two ints. The result stops at the ends of the int range.</summary>
    public static int SaturatingAdd(int left, int right)
    {
        long sum = (long)left + right;
        if (sum >= int.MaxValue)
        {
            return int.MaxValue;
        }

        if (sum <= int.MinValue)
        {
            return int.MinValue;
        }

        return (int)sum;
    }

    /// <summary>Multiplies two ints. The result stops at the ends of the int range.</summary>
    public static int SaturatingMultiply(int left, int right)
    {
        long product = (long)left * right;
        if (product >= int.MaxValue)
        {
            return int.MaxValue;
        }

        if (product <= int.MinValue)
        {
            return int.MinValue;
        }

        return (int)product;
    }
}
