namespace Strategy.Ai.Orders;

/// <summary>
/// The one choice that turns a ranked staff list into the order to play.
/// A kill, a rage skill, or a base stays the order. When the next line is within <see cref="Close"/> points
/// and steps onto a forest or a hill, that step is the order.
/// The tactical commander and the offline model both use this, so they cannot disagree.
/// </summary>
public static class StaffChoice
{
    /// <summary>Score gap, in points, inside which a forest or hill step may replace the leading line.</summary>
    public const int Close = 250;

    /// <summary>Lines below this score are finish and ambush, and they are not offered as staff.</summary>
    public const int StaffScore = 1000;

    /// <summary>How many ranked lines a briefing shows.</summary>
    public const int StaffLines = 6;

    /// <summary>The leading lines a commander or a model is allowed to choose from.</summary>
    public static List<AiOrder> Staff(IReadOnlyList<AiOrder> ranked)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        var staff = new List<AiOrder>();
        foreach (AiOrder order in ranked)
        {
            if (order.Score < StaffScore)
            {
                continue;
            }

            staff.Add(order);
            if (staff.Count == StaffLines)
            {
                break;
            }
        }

        return staff;
    }

    /// <summary>
    /// Picks the order to play. <paramref name="terrain"/> names the ground under a hex, or null when the hex is unknown.
    /// An empty list yields an advance, which the caller replaces when a lower-scored order still exists.
    /// </summary>
    public static AiOrder Pick(IReadOnlyList<AiOrder> staff, Func<HexCoord, string?> terrain)
    {
        ArgumentNullException.ThrowIfNull(staff);
        ArgumentNullException.ThrowIfNull(terrain);
        if (staff.Count == 0)
        {
            return new AiOrder(AiOrderKind.AdvancePhase, 0);
        }

        AiOrder first = staff[0];
        if (staff.Count == 1 || Decisive(first) || first.Score - staff[1].Score > Close)
        {
            return first;
        }

        return OpensGround(staff[1], terrain) ? staff[1] : first;
    }

    private static bool Decisive(AiOrder order)
    {
        if (order.Score >= 4500 || order.Kind == AiOrderKind.UseSkill)
        {
            return true;
        }

        return order.Kind == AiOrderKind.DestroyBuilding && order.Score >= 5000;
    }

    private static bool OpensGround(AiOrder order, Func<HexCoord, string?> terrain)
    {
        if (order.Kind != AiOrderKind.Move || order.Destination is not HexCoord tile)
        {
            return false;
        }

        string? ground = terrain(tile);
        return ground is "Forest" or "Hill";
    }
}
