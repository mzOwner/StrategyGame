using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Ai.Plan;

/// <summary>
/// Reads one side of a battle and assigns every unit a job.
/// The strategic engine chooses the stance first. Defend sends the army back to a friendly base.
/// On an assault, the priority enemy is their lead when that lead is visible, otherwise the weakest visible enemy.
/// A unit closer to an enemy supply than to that enemy raids the supply.
/// The lead holds its hex when an ally is already closer and the lead cannot strike yet.
/// </summary>
public static class BattlePlan
{
    /// <summary>Draws the battle for <paramref name="ownerId"/> from the units and buildings currently in the match.</summary>
    public static BattlePicture Look(Match match, int ownerId)
    {
        return Examine(match, ownerId).Picture;
    }

    /// <summary>
    /// One fresh reading of <paramref name="ownerId"/>.
    /// The picture and the enemy list come from the same pass over the match.
    /// </summary>
    internal static FieldReading Examine(Match match, int ownerId)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        BattleSurvey survey = BattleSurvey.Take(match, ownerId);
        BattleIntent intent = StrategicEngine.Choose(match, survey);
        List<Unit> own = survey.Own;
        HexCoord anchor = own.Count == 0 ? default : Anchor(match, own);
        Unit? priority = ChoosePriority(match, survey.Hostile, anchor);
        var ground = new Ground(match, ownerId);
        var assignments = new List<UnitAssignment>(own.Count);
        foreach (Unit unit in own)
        {
            assignments.Add(Assign(match, unit, own, priority, intent, ground));
        }

        var picture = new BattlePicture(ownerId, intent, priority?.Id, assignments);
        return new FieldReading(picture, survey);
    }

    private static UnitAssignment Assign(
        Match match,
        Unit unit,
        List<Unit> own,
        Unit? priority,
        BattleIntent intent,
        Ground ground)
    {
        if (intent.Doctrine == BattleDoctrine.Defend)
        {
            Building? friendly = ground.NearestBase(unit.Position);
            if (friendly is not null)
            {
                return new UnitAssignment(unit.Id, BattleRole.Screen, friendly.Position);
            }
        }

        Building? supply = ground.NearestSupply(unit.Position);
        int enemyDistance = priority is null ? int.MaxValue : unit.Position.DistanceTo(priority.Position);
        int supplyDistance = supply is null ? int.MaxValue : unit.Position.DistanceTo(supply.Position);
        bool lead = match.IsLead(unit.Id);
        if (!lead && supply is not null && supplyDistance < enemyDistance)
        {
            return new UnitAssignment(unit.Id, BattleRole.Raid, supply.Position);
        }

        if (lead && priority is not null && !match.IsWithinAttackRange(unit.Id, priority.Position) && AllyIsCloser(unit, own, priority))
        {
            return new UnitAssignment(unit.Id, BattleRole.Guard, unit.Position);
        }

        if (priority is not null)
        {
            return new UnitAssignment(unit.Id, BattleRole.Press, priority.Position);
        }

        if (supply is not null)
        {
            return new UnitAssignment(unit.Id, BattleRole.Press, supply.Position);
        }

        Building? home = ground.NearestHome(unit.Position);
        return new UnitAssignment(unit.Id, BattleRole.Press, home?.Position ?? unit.Position);
    }

    private static bool AllyIsCloser(Unit lead, List<Unit> own, Unit priority)
    {
        int leadDistance = lead.Position.DistanceTo(priority.Position);
        foreach (Unit ally in own)
        {
            if (ally.Id != lead.Id && ally.Position.DistanceTo(priority.Position) < leadDistance)
            {
                return true;
            }
        }

        return false;
    }

    private static Unit? ChoosePriority(Match match, List<Unit> enemies, HexCoord anchor)
    {
        Unit? best = null;
        foreach (Unit enemy in enemies)
        {
            if (best is null || BetterTarget(match, enemy, best, anchor))
            {
                best = enemy;
            }
        }

        return best;
    }

    private static bool BetterTarget(Match match, Unit candidate, Unit current, HexCoord anchor)
    {
        bool candidateLeads = match.IsLead(candidate.Id);
        bool currentLeads = match.IsLead(current.Id);
        if (candidateLeads != currentLeads)
        {
            return candidateLeads;
        }

        if (candidate.Stats.Health != current.Stats.Health)
        {
            return candidate.Stats.Health < current.Stats.Health;
        }

        int candidateDistance = candidate.Position.DistanceTo(anchor);
        int currentDistance = current.Position.DistanceTo(anchor);
        if (candidateDistance != currentDistance)
        {
            return candidateDistance < currentDistance;
        }

        return candidate.Id.Value < current.Id.Value;
    }

    private static HexCoord Anchor(Match match, List<Unit> own)
    {
        foreach (Unit unit in own)
        {
            if (match.IsLead(unit.Id))
            {
                return unit.Position;
            }
        }

        return own[0].Position;
    }

    /// <summary>Bases and supplies grouped once for every unit in this look.</summary>
    private readonly struct Ground
    {
        private readonly List<Building> _bases;
        private readonly List<Building> _supplies;
        private readonly List<Building> _homes;

        public Ground(Match match, int ownerId)
        {
            _bases = [];
            _supplies = [];
            _homes = [];
            foreach (Building building in match.Buildings)
            {
                if (match.SameSide(building.OwnerId, ownerId))
                {
                    if (building.Kind == BuildingKind.Base)
                    {
                        _bases.Add(building);
                    }

                    continue;
                }

                if (building.Kind == BuildingKind.Supply)
                {
                    _supplies.Add(building);
                }

                if (building.Kind is BuildingKind.Base or BuildingKind.Supply)
                {
                    _homes.Add(building);
                }
            }
        }

        public Building? NearestBase(HexCoord from)
        {
            return Nearest(_bases, from);
        }

        public Building? NearestSupply(HexCoord from)
        {
            return Nearest(_supplies, from);
        }

        public Building? NearestHome(HexCoord from)
        {
            return Nearest(_homes, from);
        }

        private static Building? Nearest(List<Building> buildings, HexCoord from)
        {
            Building? nearest = null;
            int best = int.MaxValue;
            foreach (Building building in buildings)
            {
                int distance = from.DistanceTo(building.Position);
                if (nearest is null || distance < best || (distance == best && building.Id.Value < nearest.Id.Value))
                {
                    nearest = building;
                    best = distance;
                }
            }

            return nearest;
        }
    }
}

/// <summary>The picture and the survey taken together for one decision.</summary>
internal sealed record FieldReading(BattlePicture Picture, BattleSurvey Survey);
