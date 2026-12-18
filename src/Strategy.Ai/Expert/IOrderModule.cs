using Strategy.Ai;
using Strategy.Ai.Orders;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>Proposes orders for one unit from a position reading. The ranker keeps the highest score.</summary>
internal interface IOrderModule
{
    /// <summary>Adds this module's orders for <paramref name="unit"/>. An empty addition is a pass.</summary>
    void Contribute(List<AiOrder> orders, Match match, Unit unit, PositionReading reading);
}
