using Strategy.Ai.Debug;
using Strategy.Ai.Orders;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;

namespace Strategy.Ai.Command;

/// <summary>How far an automated battle ran before it ended or yielded to a player.</summary>
public readonly record struct BattleOutcome(int Decisions, bool Completed, int ActivePlayer, TurnPhase Phase, bool Rejected);

/// <summary>
/// Runs seated commanders through a match.
/// A campaign seats only the enemy owners, so the simulation stops when the human player's turn begins.
/// Auto-mode seats every owner and plays the battle through.
/// </summary>
public static class BattleSimulation
{
    /// <summary>
    /// Plays <paramref name="owners"/> while one of them is on the active side.
    /// Every seated owner on that side is considered before the window advances.
    /// Stops when the match ends, the decision cap is reached, or the active side has no seat.
    /// </summary>
    public static BattleOutcome Run(
        Match match,
        ISideCommander commander,
        IReadOnlySet<int> owners,
        int decisionLimit,
        DebugLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(commander);
        ArgumentNullException.ThrowIfNull(owners);
        if (decisionLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(decisionLimit), decisionLimit, "A simulation needs at least one decision.");
        }

        (int decisions, bool rejected) = Decide(match, commander, seated: owners.Contains, decisionLimit, allowAdvance: true, log);
        return new BattleOutcome(decisions, match.IsComplete, match.ActivePlayerIndex, match.Phase, rejected);
    }

    /// <summary>
    /// Plays the rest of the side <paramref name="ownerId"/> belongs to.
    /// Every owner on that side is considered. <see cref="BattleOutcome.Decisions"/> is the number of orders issued.
    /// </summary>
    public static BattleOutcome RunTurn(Match match, ISideCommander commander, int ownerId, int decisionLimit, DebugLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(commander);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (decisionLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(decisionLimit), decisionLimit, "A turn needs at least one decision.");
        }

        int side = match.Sides.SideOf(ownerId);
        (int decisions, bool rejected) = Decide(
            match,
            commander,
            seated: owner => match.Sides.SideOf(owner) == side,
            decisionLimit,
            allowAdvance: true,
            log);
        return new BattleOutcome(decisions, match.IsComplete, match.ActivePlayerIndex, match.Phase, rejected);
    }

    /// <summary>
    /// Issues unit orders for <paramref name="owners"/> on the active side and stops before the window advances.
    /// </summary>
    public static BattleOutcome RunActions(
        Match match,
        ISideCommander commander,
        IReadOnlySet<int> owners,
        int decisionLimit,
        DebugLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(commander);
        ArgumentNullException.ThrowIfNull(owners);
        if (decisionLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(decisionLimit), decisionLimit, "A simulation needs at least one decision.");
        }

        (int decisions, bool rejected) = Decide(match, commander, owners.Contains, decisionLimit, allowAdvance: false, log);
        return new BattleOutcome(decisions, match.IsComplete, match.ActivePlayerIndex, match.Phase, rejected);
    }

    private static (int Decisions, bool Rejected) Decide(
        Match match,
        ISideCommander commander,
        Func<int, bool> seated,
        int decisionLimit,
        bool allowAdvance,
        DebugLog? log)
    {
        int decisions = 0;
        int jobsTurn = -1;
        int jobsSide = -1;
        bool rejected = false;
        while (!match.IsComplete && decisions < decisionLimit)
        {
            if (!SideOrders.TrySelect(match, commander, seated, out int owner, out AiOrder order)
                || (!allowAdvance && order.Kind == AiOrderKind.AdvancePhase))
            {
                break;
            }

            if (log is not null && match.Phase == TurnPhase.Action && (jobsTurn != match.TurnNumber || jobsSide != match.ActiveSide))
            {
                for (int ally = 0; ally < match.Sides.PlayerCount; ally++)
                {
                    if (match.SideIsActive(ally) && seated(ally))
                    {
                        BattleLog.WriteJobs(log, match, ally);
                    }
                }

                jobsTurn = match.TurnNumber;
                jobsSide = match.ActiveSide;
            }

            if (log is null)
            {
                if (!commander.TryApply(match, owner, order))
                {
                    rejected = true;
                    break;
                }

                decisions++;
                continue;
            }

            BattleLog.FieldView before = BattleLog.Capture(match);
            log.Write("order", BattleLog.DescribeOrder(match, order));
            if (!commander.TryApply(match, owner, order))
            {
                log.Write("result", "rejected");
                rejected = true;
                break;
            }

            decisions++;
            log.Write("result", before.Describe(match, order));
        }

        if (log is not null && (match.IsComplete || rejected || decisions < decisionLimit))
        {
            WriteStop(log, match, decisions, rejected);
        }

        return (decisions, rejected);
    }

    private static void WriteStop(DebugLog log, Match match, int decisions, bool rejected)
    {
        if (match.IsComplete)
        {
            string winner = match.Winner is int side ? $"Side {side + 1}" : "Draw";
            log.Write("battle", $"Match complete. {winner}. {decisions} decisions. Turn {match.TurnNumber}.");
            BattleLog.WriteRoster(log, match);
            return;
        }

        if (rejected)
        {
            log.Write("battle", $"Stopped. The match rejected the order. Turn {match.TurnNumber} player {match.ActivePlayerIndex + 1} {match.Phase}.");
            return;
        }

        log.Write("battle", $"Paused. Player {match.ActivePlayerIndex + 1} {match.Phase}. {decisions} decisions.");
    }
}
