using Strategy.Ai;
using Strategy.Ai.Orders;
using Strategy.Core.Maps;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>Hides on a forest, or finishes the activation when no sharper order was taken.</summary>
internal sealed class PostureModule : IOrderModule
{
    public void Contribute(List<AiOrder> orders, Match match, Unit unit, PositionReading reading)
    {
        if (!match.IsAmbushing(unit.Id)
            && !match.IsNormalActivationComplete(unit.Id)
            && match.Map.Contains(unit.Position)
            && match.Map.GetTile(unit.Position).Terrain == TerrainType.Forest)
        {
            orders.Add(new AiOrder(AiOrderKind.Ambush, 250, unit.Id));
        }

        if (!match.IsNormalActivationComplete(unit.Id))
        {
            orders.Add(new AiOrder(AiOrderKind.Finish, 100, unit.Id));
        }
    }
}
