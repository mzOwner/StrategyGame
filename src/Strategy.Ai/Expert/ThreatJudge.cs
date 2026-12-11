using Strategy.Core.Buildings;
using Strategy.Core.Combat;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Stats;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>
/// Threats around a hex: a tower shot, an enemy who can destroy the unit, and a lane a step would open.
/// A removed enemy is one this blow would defeat, so that enemy is not counted as still standing there.
/// </summary>
internal static class ThreatJudge
{
    public static bool Exposed(Match match, Unit unit, HexCoord tile, EntityId? removed, IReadOnlyList<Unit>? hostile = null)
    {
        if (TowerKills(match, unit, tile))
        {
            return true;
        }

        foreach (Unit enemy in hostile ?? BattleRoster.VisibleEnemies(match, unit.OwnerId))
        {
            if (enemy.Id == removed || !MovementRules.IsWithinRange(enemy.Position, tile, enemy.Stats.MinimumRange, enemy.Stats.Range))
            {
                continue;
            }

            CombatPreview them = match.GetCombatPreview(enemy.Id);
            if (MoraleRank.FromTotal(them.Morale).IsStunned)
            {
                continue;
            }

            CombatPreview us = match.PreviewCombat(unit.Id, tile);
            if (ExchangeJudge.Hit(match, them, us, percent: 100) >= unit.Stats.Health)
            {
                return true;
            }
        }

        return false;
    }

    public static bool TowerKills(Match match, Unit unit, HexCoord tile)
    {
        return TowerDamage(match, unit, tile) >= unit.Stats.Health;
    }

    public static int TowerDamage(Match match, Unit unit, HexCoord tile)
    {
        int defense = match.PreviewCombat(unit.Id, tile).Block;
        int total = 0;
        foreach (Building building in match.Buildings)
        {
            if (building.OwnerId == unit.OwnerId || building.Kind != BuildingKind.Tower)
            {
                continue;
            }

            int level = match.GetBuildingLevel(building);
            if (level <= 0 || tile.DistanceTo(building.Position) > level)
            {
                continue;
            }

            int dealt = CombatFormulas.Strike(level, defense);
            total += dealt == 0 ? 1 : dealt;
        }

        return total;
    }

    public static bool OpensLane(Match match, Unit unit, HexCoord tile, IReadOnlyList<Unit>? hostile = null)
    {
        foreach (Unit enemy in hostile ?? BattleRoster.VisibleEnemies(match, unit.OwnerId))
        {
            int before = Lane(match, enemy, unit, unit.Position);
            int after = Lane(match, enemy, unit, tile);
            if (after < before)
            {
                return true;
            }
        }

        return false;
    }

    public static int NearestEnemyDistance(Match match, Unit unit, HexCoord tile, IReadOnlyList<Unit>? hostile = null)
    {
        int best = 0;
        foreach (Unit enemy in hostile ?? BattleRoster.VisibleEnemies(match, unit.OwnerId))
        {
            int distance = tile.DistanceTo(enemy.Position);
            if (best == 0 || distance < best)
            {
                best = distance;
            }
        }

        return best;
    }

    public static bool Blocked(Match match, Unit unit, HexCoord tile)
    {
        EntityId? occupant = match.Map.GetTile(tile).Occupant;
        return occupant is not null && occupant != unit.Id;
    }

    private static int Lane(Match match, Unit subject, Unit mover, HexCoord standing)
    {
        return PositionMorale.Steps(subject.Position, neighbor =>
        {
            if (!match.Map.Contains(neighbor))
            {
                return default;
            }

            HexTile ground = match.Map.GetTile(neighbor);
            bool hostile = neighbor == standing;
            if (!hostile && ground.Occupant is EntityId id && id != mover.Id && match.FindUnit(id) is Unit other)
            {
                hostile = other.IsAlive && !match.SameSide(other.OwnerId, subject.OwnerId) && match.IsVisibleTo(other.Id, mover.OwnerId);
            }

            return new AdjacentHex(hostile, ground.Terrain == TerrainType.Mountain);
        });
    }
}
