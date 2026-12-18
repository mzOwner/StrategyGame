using Strategy.Ai;
using Strategy.Ai.Orders;
using Strategy.Ai.Plan;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>
/// Ranks the orders proposed by each <see cref="IOrderModule"/>.
/// Every ranking reads the match again. A module's sharper action outranks the jobs from that reading.
/// Equal scores keep the earlier unit. <see cref="StaffChoice"/> then picks the line to play.
/// </summary>
internal static class ExpertOrders
{
    private static readonly IOrderModule[] Modules =
    [
        new StrikeModule(),
        new BuildingModule(),
        new SkillModule(),
        new MoveModule(),
        new PostureModule()
    ];

    public static AiOrder Best(Match match, int ownerId)
    {
        List<AiOrder> ranked = Rank(match, ownerId);
        List<AiOrder> staff = StaffChoice.Staff(ranked);
        if (staff.Count == 0)
        {
            return ranked.Count == 0 ? new AiOrder(AiOrderKind.AdvancePhase, 0) : ranked[0];
        }

        return StaffChoice.Pick(staff, tile => TerrainName(match, tile));
    }

    private static string? TerrainName(Match match, HexCoord tile)
    {
        return match.Map.Contains(tile) ? match.Map.GetTile(tile).Terrain.ToString() : null;
    }

    public static List<AiOrder> Rank(Match match, int ownerId)
    {
        if (match.Phase != TurnPhase.Action)
        {
            return [new AiOrder(AiOrderKind.AdvancePhase, 1)];
        }

        return Rank(match, BattlePlan.Examine(match, ownerId));
    }

    /// <summary>Ranks orders from a reading already taken for this decision.</summary>
    internal static List<AiOrder> Rank(Match match, FieldReading field)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(field);
        BattlePicture picture = field.Picture;
        List<Unit> hostile = field.Survey.Hostile;
        var orders = new List<AiOrder>();
        foreach (Unit unit in field.Survey.Units)
        {
            if (!BattleRoster.CanOrder(match, unit, field.Survey.OwnerId))
            {
                continue;
            }

            PositionReading reading = PositionReading.For(match, unit, picture, hostile);
            foreach (IOrderModule module in Modules)
            {
                module.Contribute(orders, match, unit, reading);
            }
        }

        orders.Sort(static (left, right) =>
        {
            int byScore = right.Score.CompareTo(left.Score);
            if (byScore != 0)
            {
                return byScore;
            }

            int byActor = BattleRoster.Id(left.ActorId).CompareTo(BattleRoster.Id(right.ActorId));
            if (byActor != 0)
            {
                return byActor;
            }

            int byKind = left.Kind.CompareTo(right.Kind);
            if (byKind != 0)
            {
                return byKind;
            }

            return BattleRoster.Id(left.TargetId).CompareTo(BattleRoster.Id(right.TargetId));
        });
        return orders;
    }
}
