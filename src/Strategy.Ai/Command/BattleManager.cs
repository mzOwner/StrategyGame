using Strategy.Ai.Debug;
using Strategy.Ai.Plan;
using Strategy.Core.Sessions;

namespace Strategy.Ai.Command;

/// <summary>
/// Runs one side, or every seated side, from the battle picture.
/// A turn passes through Start, every unit order, and End. A battle repeats that until the match ends or a human seat begins.
/// </summary>
public sealed class BattleManager
{
    private readonly ISideCommander _commander;

    /// <summary>Uses the local tactical commander when <paramref name="commander"/> is null.</summary>
    public BattleManager(ISideCommander? commander = null)
    {
        _commander = commander ?? new TacticalCommander();
    }

    /// <summary>The current reading for <paramref name="ownerId"/>.</summary>
    public BattlePicture Look(Match match, int ownerId)
    {
        return BattlePlan.Look(match, ownerId);
    }

    /// <summary>
    /// Plays the rest of the side <paramref name="ownerId"/> belongs to, including the phase changes around the orders.
    /// <see cref="BattleOutcome.Decisions"/> is zero when that side is not active.
    /// <see cref="BattleOutcome.Rejected"/> is true when the match refuses the order.
    /// </summary>
    public BattleOutcome PlayTurn(Match match, int ownerId, int decisionLimit, DebugLog? log = null)
    {
        return BattleSimulation.RunTurn(match, _commander, ownerId, decisionLimit, log);
    }

    /// <summary>
    /// Issues unit orders for <paramref name="owners"/> and stops before the side window advances.
    /// </summary>
    public BattleOutcome PlayActions(Match match, IReadOnlySet<int> owners, int decisionLimit, DebugLog? log = null)
    {
        return BattleSimulation.RunActions(match, _commander, owners, decisionLimit, log);
    }

    /// <summary>
    /// Plays every seated owner on the active side until the match ends, the cap is hit, or an unseated side becomes active.
    /// </summary>
    public BattleOutcome Play(Match match, IReadOnlySet<int> owners, int decisionLimit, DebugLog? log = null)
    {
        return BattleSimulation.Run(match, _commander, owners, decisionLimit, log);
    }
}
