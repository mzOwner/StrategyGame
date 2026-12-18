using Strategy.Ai.Expert;
using Strategy.Ai.Orders;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;

namespace Strategy.Ai.Command;

/// <summary>
/// Chooses one legal order for one owner on the side whose window is open.
/// <see cref="SideOrders"/> asks every owner on that side and keeps the sharper order. The other side is not ordered.
/// The strategic engine chooses assault, defend, or siege. The plan then presses the priority enemy, raids a nearer supply, holds the lead, or screens a friendly base.
/// The order breaks the plan when the position has a sharper action: a kill, a tile that makes the next blow a kill,
/// a rage skill that changes the blow, a step off a hex that would destroy the unit, or the last enemy base.
/// <see cref="StaffChoice"/> then keeps that line, or takes the next one when it is close and steps onto a forest or a hill.
/// The same position always yields the same order. The match still accepts or rejects it.
/// </summary>
public sealed class TacticalCommander : ISideCommander
{
    /// <summary>
    /// Issues the order <see cref="Choose"/> selected.
    /// Returns false when the match is over, <paramref name="ownerId"/> is not on the active side, or the match rejects the order.
    /// </summary>
    public bool TryStep(Match match, int ownerId)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (match.IsComplete || !match.SideIsActive(ownerId))
        {
            return false;
        }

        return TryApply(match, ownerId, Choose(match, ownerId));
    }

    /// <inheritdoc />
    public bool TryApply(Match match, int ownerId, AiOrder order)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (match.IsComplete || !match.SideIsActive(ownerId))
        {
            return false;
        }

        return OrderExecutor.Execute(match, order);
    }

    /// <summary>
    /// The order this commander would issue. <paramref name="ownerId"/> must be on the active side.
    /// </summary>
    public AiOrder Choose(Match match, int ownerId)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (!match.SideIsActive(ownerId))
        {
            throw new InvalidOperationException($"Owner {ownerId} is not on the active side.");
        }

        if (match.Phase != TurnPhase.Action)
        {
            return new AiOrder(AiOrderKind.AdvancePhase, 0);
        }

        return ExpertOrders.Best(match, ownerId);
    }
}
