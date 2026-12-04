namespace Strategy.Core.Experience;

/// <summary>
/// Experience earned from one blow. The battle records the result and does not change a level.
/// </summary>
public static class ExperienceFormulas
{
    /// <summary>
    /// Experience for defeating an enemy whose combined level is <paramref name="enemy"/>,
    /// struck by a unit whose combined level is <paramref name="ours"/>.
    /// Combined level is the unit level plus the general level. A missing general adds zero.
    /// The pay is <c>enemy * enemy * enemy / (enemy + ours) / 2</c>, rounded to the nearest point.
    /// A peer whose unit and general are both level L pays <c>L * L</c>. An enemy of zero pays nothing.
    /// </summary>
    public static int Pay(int enemy, int ours)
    {
        if (enemy < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(enemy), enemy, "Enemy level cannot be negative.");
        }

        if (ours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ours), ours, "Striker level cannot be negative.");
        }

        if (enemy == 0)
        {
            return 0;
        }

        long weight = (long)enemy + ours;
        long cubed = (long)enemy * enemy * enemy;
        long rounded = (cubed + weight) / (weight * 2);
        return rounded >= int.MaxValue ? int.MaxValue : (int)rounded;
    }
}
