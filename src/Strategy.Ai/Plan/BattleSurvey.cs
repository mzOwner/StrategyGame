using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Plan;

/// <summary>
/// One pass over the match for a single decision.
/// The commander takes a new survey before every order.
/// </summary>
internal sealed class BattleSurvey
{
    private BattleSurvey(
        int ownerId,
        List<Unit> units,
        List<Unit> own,
        List<Unit> hostile,
        int ownPower,
        int enemyPower,
        bool enemySeen)
    {
        OwnerId = ownerId;
        Units = units;
        Own = own;
        Hostile = hostile;
        OwnPower = ownPower;
        EnemyPower = enemyPower;
        EnemySeen = enemySeen;
    }

    /// <summary>The owner this survey was drawn for.</summary>
    public int OwnerId { get; }

    /// <summary>Every unit in the match, in id order.</summary>
    public List<Unit> Units { get; }

    /// <summary>Living units of <see cref="OwnerId"/> that are still under orders, in id order.</summary>
    public List<Unit> Own { get; }

    /// <summary>Visible living enemies, in id order. A hidden unit is omitted.</summary>
    public List<Unit> Hostile { get; }

    /// <summary>Fighting power of the acting side's units that are still in the fight. A routing unit is omitted.</summary>
    public int OwnPower { get; }

    /// <summary>Fighting power of <see cref="Hostile"/>.</summary>
    public int EnemyPower { get; }

    /// <summary>True when <see cref="Hostile"/> has a unit.</summary>
    public bool EnemySeen { get; }

    /// <summary>Reads <paramref name="ownerId"/> from the units currently in the match.</summary>
    public static BattleSurvey Take(Match match, int ownerId)
    {
        var units = new List<Unit>(match.Units);
        units.Sort(static (left, right) => left.Id.Value.CompareTo(right.Id.Value));
        var own = new List<Unit>();
        var hostile = new List<Unit>();
        int ownPower = 0;
        int enemyPower = 0;
        bool enemySeen = false;
        foreach (Unit unit in units)
        {
            if (!unit.IsAlive)
            {
                continue;
            }

            if (match.SameSide(unit.OwnerId, ownerId))
            {
                if (match.IsRouting(unit.Id))
                {
                    continue;
                }

                ownPower = RuleLimits.SaturatingAdd(ownPower, StrategicEngine.UnitPower(match, unit));
                if (unit.OwnerId == ownerId)
                {
                    own.Add(unit);
                }

                continue;
            }

            if (!match.IsVisibleTo(unit.Id, ownerId))
            {
                continue;
            }

            enemySeen = true;
            enemyPower = RuleLimits.SaturatingAdd(enemyPower, StrategicEngine.UnitPower(match, unit));
            hostile.Add(unit);
        }

        return new BattleSurvey(ownerId, units, own, hostile, ownPower, enemyPower, enemySeen);
    }
}
