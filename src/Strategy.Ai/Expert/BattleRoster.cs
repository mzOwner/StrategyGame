using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Stats;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>Stable lists of the units and buildings a module is allowed to consider.</summary>
internal static class BattleRoster
{
    public static bool CanOrder(Match match, Unit unit, int ownerId)
    {
        if (!unit.IsAlive || unit.OwnerId != ownerId || match.IsRouting(unit.Id))
        {
            return false;
        }

        return !MoraleRank.FromTotal(match.GetCombatPreview(unit.Id).Morale).IsStunned;
    }

    public static int BaseCount(Match match)
    {
        int count = 0;
        foreach (Building building in match.Buildings)
        {
            if (building.Kind == BuildingKind.Base)
            {
                count++;
            }
        }

        return count;
    }

    public static List<HexCoord> Sorted(IReadOnlyList<HexCoord> tiles)
    {
        var copy = new List<HexCoord>(tiles);
        copy.Sort(static (left, right) =>
        {
            int byQ = left.Q.CompareTo(right.Q);
            return byQ != 0 ? byQ : left.R.CompareTo(right.R);
        });
        return copy;
    }

    public static bool CloserKey(HexCoord candidate, HexCoord current)
    {
        return candidate.Q < current.Q || (candidate.Q == current.Q && candidate.R < current.R);
    }

    public static List<Unit> VisibleEnemies(Match match, int ownerId)
    {
        var units = new List<Unit>();
        foreach (Unit unit in OrderedUnits(match))
        {
            if (unit.IsAlive && !match.SameSide(unit.OwnerId, ownerId) && match.IsVisibleTo(unit.Id, ownerId))
            {
                units.Add(unit);
            }
        }

        return units;
    }

    public static List<Unit> OrderedUnits(Match match)
    {
        var units = new List<Unit>(match.Units);
        units.Sort(static (left, right) => left.Id.Value.CompareTo(right.Id.Value));
        return units;
    }

    public static List<Building> OrderedBuildings(Match match)
    {
        var buildings = new List<Building>(match.Buildings);
        buildings.Sort(static (left, right) => left.Id.Value.CompareTo(right.Id.Value));
        return buildings;
    }

    public static int Id(EntityId? id)
    {
        return id?.Value ?? 0;
    }
}
