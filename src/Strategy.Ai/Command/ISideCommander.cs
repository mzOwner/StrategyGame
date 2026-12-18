using Strategy.Ai.Orders;
using Strategy.Core.Sessions;

namespace Strategy.Ai.Command;

/// <summary>Chooses and issues one order for an owner on the active side.</summary>
public interface ISideCommander
{
    /// <summary>The order this commander would issue. <paramref name="ownerId"/> must be on the active side.</summary>
    AiOrder Choose(Match match, int ownerId);

    /// <summary>
    /// Issues one order.
    /// Returns false when the match is over, <paramref name="ownerId"/> is not on the active side, or the match rejects the order.
    /// </summary>
    bool TryStep(Match match, int ownerId);

    /// <summary>
    /// Applies an order <see cref="Choose"/> already returned.
    /// Returns false when the match is over, <paramref name="ownerId"/> is not on the active side, or the match rejects the order.
    /// A model order the match rejects falls back to the tactical order.
    /// </summary>
    bool TryApply(Match match, int ownerId, AiOrder order);
}
