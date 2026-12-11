using Strategy.Core.Combat;

namespace Strategy.Core.Units;

/// <summary>
/// Permanent grade of a unit. It is separate from morale rank and from level.
/// A new unit is <see cref="Recruit"/>. The same percent applies at every level.
/// </summary>
public enum UnitRank
{
    /// <summary>Starting grade. Combat stats stay at the grown values.</summary>
    Recruit = 1,

    /// <summary>Second grade. Adds 6 percent.</summary>
    Regular = 2,

    /// <summary>Third grade. Adds 14 percent.</summary>
    Veteran = 3,

    /// <summary>Fourth grade. Adds 24 percent.</summary>
    Elite = 4,

    /// <summary>Fifth grade. Adds 36 percent.</summary>
    Champion = 5,

    /// <summary>Sixth grade. Adds 50 percent.</summary>
    Hero = 6,

    /// <summary>Seventh grade. Adds 66 percent.</summary>
    Legend = 7
}

/// <summary>
/// Rank bonus on grown combat stats.
/// Each step adds 2 percentage points more than the step before it, and the first step is 6.
/// Health, attack, defense, accuracy, evasion, and critical take the percent. Movement and range do not.
/// </summary>
public static class UnitRanks
{
    /// <summary>Percent added to a grown combat stat. Recruit is 0.</summary>
    public static int BonusPercent(UnitRank rank)
    {
        int step = RequireStep(rank);
        int aboveRecruit = step - 1;
        return aboveRecruit * (aboveRecruit + 5);
    }

    /// <summary>
    /// Applies this rank to one grown stat.
    /// The result rounds to the nearest integer, and a tie rounds away from zero.
    /// </summary>
    public static int Apply(int grownStat, UnitRank rank)
    {
        return CombatFormulas.Scale(grownStat, 100 + BonusPercent(rank));
    }

    private static int RequireStep(UnitRank rank)
    {
        int step = (int)rank;
        if (step < (int)UnitRank.Recruit || step > (int)UnitRank.Legend || !Enum.IsDefined(rank))
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Unit rank must be from Recruit through Legend.");
        }

        return step;
    }
}
