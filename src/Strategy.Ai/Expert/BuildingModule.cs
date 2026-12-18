using Strategy.Ai;
using Strategy.Ai.Orders;
using Strategy.Core.Buildings;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>
/// Destroys an enemy building in range.
/// The last base outranks a fight. Any other building waits when the unit is standing on a hex that would destroy it.
/// </summary>
internal sealed class BuildingModule : IOrderModule
{
    public void Contribute(List<AiOrder> orders, Match match, Unit unit, PositionReading reading)
    {
        if (!match.HasAttackAction(unit.Id))
        {
            return;
        }

        foreach (Building building in BattleRoster.OrderedBuildings(match))
        {
            if (match.SameSide(building.OwnerId, unit.OwnerId) || !match.IsWithinAttackRange(unit.Id, building.Position))
            {
                continue;
            }

            bool lastBase = building.Kind == BuildingKind.Base && BattleRoster.BaseCount(match) == 1;
            int score = building.Kind switch
            {
                BuildingKind.Base when lastBase => 12000,
                BuildingKind.Base => 5000,
                BuildingKind.Supply => 4300,
                BuildingKind.Tower => 3600,
                _ => 2000
            };
            if (ThreatJudge.Exposed(match, unit, unit.Position, removed: null, reading.Hostile) && !lastBase)
            {
                score = 200;
            }

            orders.Add(new AiOrder(AiOrderKind.DestroyBuilding, score, unit.Id, building.Id));
        }
    }
}
