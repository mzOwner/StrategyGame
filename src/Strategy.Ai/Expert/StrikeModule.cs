using Strategy.Ai;
using Strategy.Ai.Orders;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>Attacks from the current hex when the exchange is worth taking and a tower would not destroy the unit.</summary>
internal sealed class StrikeModule : IOrderModule
{
    public void Contribute(List<AiOrder> orders, Match match, Unit unit, PositionReading reading)
    {
        if (!match.HasAttackAction(unit.Id) || reading.Here.Score <= 0)
        {
            return;
        }

        if (ThreatJudge.TowerKills(match, unit, unit.Position) && !reading.Here.EndsBattle)
        {
            return;
        }

        orders.Add(new AiOrder(AiOrderKind.Attack, 3000 + reading.Here.Score, unit.Id, reading.Here.Target));
    }
}
