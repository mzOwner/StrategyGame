using Strategy.Ai;
using Strategy.Ai.Orders;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>
/// Steps to a hex that improves the next blow, closes on the plan's goal, or leaves a hex that would destroy the unit.
/// The lead who is holding does not step unless that hex is already fatal.
/// </summary>
internal sealed class MoveModule : IOrderModule
{
    public void Contribute(List<AiOrder> orders, Match match, Unit unit, PositionReading reading)
    {
        if (reading.Guard && !ThreatJudge.Exposed(match, unit, unit.Position, removed: null, reading.Hostile))
        {
            return;
        }

        HexCoord? bestTile = null;
        int bestScore = 0;
        foreach (HexCoord tile in BattleRoster.Sorted(match.GetReachableTiles(unit.Id)))
        {
            if (ThreatJudge.Blocked(match, unit, tile) || ThreatJudge.TowerKills(match, unit, tile))
            {
                continue;
            }

            Blow blow = ExchangeJudge.BestBlow(match, unit, tile, reading.Percent, reading, static _ => true);
            EntityId? removed = blow.Kills && blow.Score > 0 ? blow.Target : null;
            if (ThreatJudge.Exposed(match, unit, tile, removed, reading.Hostile))
            {
                continue;
            }

            int score = 0;
            if (!reading.Guard && blow.Score > reading.Here.Score)
            {
                score = 3100 + blow.Score;
            }
            else if (!reading.Guard && reading.Goal is HexCoord goal && tile.DistanceTo(goal) < unit.Position.DistanceTo(goal))
            {
                int closed = unit.Position.DistanceTo(goal) - tile.DistanceTo(goal);
                score = 1000 + closed * 100;
            }

            if (ThreatJudge.Exposed(match, unit, unit.Position, removed: null, reading.Hostile))
            {
                score = Math.Max(score, 2800 + ThreatJudge.NearestEnemyDistance(match, unit, tile, reading.Hostile) * 15);
            }

            if (score <= 0)
            {
                continue;
            }

            if (ThreatJudge.OpensLane(match, unit, tile, reading.Hostile))
            {
                score += 200;
            }

            score -= ThreatJudge.TowerDamage(match, unit, tile) * 40;
            if (score <= 0)
            {
                continue;
            }

            if (bestTile is not HexCoord chosen || score > bestScore || (score == bestScore && BattleRoster.CloserKey(tile, chosen)))
            {
                bestScore = score;
                bestTile = tile;
            }
        }

        if (bestTile is HexCoord landing)
        {
            orders.Add(new AiOrder(AiOrderKind.Move, bestScore, unit.Id, Destination: landing));
        }
    }
}
