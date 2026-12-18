using Strategy.Ai.Orders;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;

namespace Strategy.Ai.Command;

/// <summary>
/// Picks the one order a side will issue next.
/// Every seated owner on the active side is asked. The highest score is kept.
/// An equal score keeps the earlier owner. When every owner would only advance, the side advances once.
/// </summary>
public static class SideOrders
{
    /// <summary>
    /// The next order for the active side, and the owner who issues it.
    /// Returns false when no seated owner is on the active side.
    /// </summary>
    public static bool TrySelect(Match match, ISideCommander commander, Func<int, bool> seated, out int ownerId, out AiOrder order)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(commander);
        ArgumentNullException.ThrowIfNull(seated);
        ownerId = -1;
        order = default;
        int bestScore = int.MinValue;
        bool found = false;
        for (int owner = 0; owner < match.Sides.PlayerCount; owner++)
        {
            if (!match.SideIsActive(owner) || !seated(owner))
            {
                continue;
            }

            if (!found)
            {
                ownerId = owner;
                order = new AiOrder(AiOrderKind.AdvancePhase, 0);
                found = true;
            }

            if (match.Phase != TurnPhase.Action)
            {
                continue;
            }

            AiOrder candidate = commander.Choose(match, owner);
            if (candidate.Kind != AiOrderKind.AdvancePhase && candidate.Score > bestScore)
            {
                bestScore = candidate.Score;
                order = candidate;
                ownerId = owner;
            }
        }

        return found;
    }
}
