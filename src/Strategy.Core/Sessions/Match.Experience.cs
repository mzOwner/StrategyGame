using Strategy.Core.Entities;
using Strategy.Core.Experience;
using Strategy.Core.Rules;
using Strategy.Core.Units;

namespace Strategy.Core.Sessions;

// Experience earned by a unit and by the general riding it.
public sealed partial class Match
{
    private readonly Dictionary<EntityId, int> _unitExperience = [];
    private readonly Dictionary<EntityId, int> _generalExperience = [];
    private readonly List<FieldedForce> _fielded = [];

    /// <summary>
    /// Experience this unit has earned. A unit that has earned none has zero.
    /// The total remains after the unit leaves the battle.
    /// </summary>
    public int GetUnitExperience(EntityId unitId)
    {
        return _unitExperience.TryGetValue(unitId, out int experience) ? experience : 0;
    }

    /// <summary>
    /// Experience this general has earned. A general that has earned none has zero.
    /// </summary>
    public int GetGeneralExperience(EntityId generalId)
    {
        return _generalExperience.TryGetValue(generalId, out int experience) ? experience : 0;
    }

    /// <summary>Records the levels this unit brought in, for the payment at the end of the battle.</summary>
    private void RememberFielded(Unit unit)
    {
        _fielded.Add(new FieldedForce(Sides.SideOf(unit.OwnerId), unit.Level, unit.General?.Level ?? 0));
    }

    /// <summary>Pays the striking unit and its general for defeating <paramref name="fallen"/>.</summary>
    private void AwardDefeat(Unit striker, Unit fallen)
    {
        int enemy = fallen.Level + (fallen.General?.Level ?? 0);
        Credit(striker, ExperienceFormulas.Pay(enemy, CombinedLevel(striker)));
    }

    /// <summary>
    /// Pays the striking unit and its general for destroying a building.
    /// The enemy level is the building owner's level.
    /// </summary>
    private void AwardBuilding(Unit striker, int ownerLevel)
    {
        Credit(striker, ExperienceFormulas.Pay(ownerLevel, CombinedLevel(striker)));
    }

    /// <summary>
    /// Pays every unit still in the battle, and the general riding it.
    /// The enemy level is the other side's average unit level plus its average general level.
    /// The winning side receives twice that pay. A draw pays the single result.
    /// </summary>
    private void AwardBattleExperience()
    {
        foreach (Unit unit in _units)
        {
            if (!unit.IsAlive)
            {
                continue;
            }

            int side = Sides.SideOf(unit.OwnerId);
            int other = side == 0 ? 1 : 0;
            int enemy = RuleLimits.SaturatingAdd(AverageUnitLevel(other), AverageGeneralLevel(other));
            int pay = ExperienceFormulas.Pay(enemy, CombinedLevel(unit));
            if (Winner == side)
            {
                pay = RuleLimits.SaturatingMultiply(pay, 2);
            }

            Credit(unit, pay);
        }
    }

    private void Credit(Unit unit, int pay)
    {
        if (pay <= 0)
        {
            return;
        }

        Add(_unitExperience, unit.Id, pay);
        if (unit.General is General general)
        {
            Add(_generalExperience, general.Id, pay);
        }
    }

    private static void Add(Dictionary<EntityId, int> totals, EntityId id, int pay)
    {
        totals.TryGetValue(id, out int current);
        totals[id] = RuleLimits.SaturatingAdd(current, pay);
    }

    private static int CombinedLevel(Unit unit)
    {
        return unit.Level + (unit.General?.Level ?? 0);
    }

    /// <summary>Average unit level of the force that side fielded. An empty side is level 1.</summary>
    private int AverageUnitLevel(int side)
    {
        long sum = 0;
        int count = 0;
        foreach (FieldedForce force in _fielded)
        {
            if (force.Side != side)
            {
                continue;
            }

            sum += force.UnitLevel;
            count++;
        }

        return count == 0 ? 1 : (int)((sum + count / 2) / count);
    }

    /// <summary>
    /// Average general level of the generals that side fielded.
    /// A unit with no general is left out. A side that fielded no general is level 1.
    /// </summary>
    private int AverageGeneralLevel(int side)
    {
        long sum = 0;
        int count = 0;
        foreach (FieldedForce force in _fielded)
        {
            if (force.Side != side || force.GeneralLevel == 0)
            {
                continue;
            }

            sum += force.GeneralLevel;
            count++;
        }

        return count == 0 ? 1 : (int)((sum + count / 2) / count);
    }

    private readonly record struct FieldedForce(int Side, int UnitLevel, int GeneralLevel);
}
