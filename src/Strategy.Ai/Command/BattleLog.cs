using Strategy.Ai.Debug;
using Strategy.Ai.Orders;
using Strategy.Ai.Plan;
using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Ai.Command;

/// <summary>Writes one battle into a <see cref="DebugLog"/> so a fight can be read after it ends.</summary>
public static class BattleLog
{
    /// <summary>Lists every unit and building currently in the match.</summary>
    public static void WriteRoster(DebugLog log, Match match)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(match);
        foreach (Unit unit in OrderedUnits(match))
        {
            string lead = match.IsLead(unit.Id) ? " lead" : "";
            string hidden = match.IsAmbushing(unit.Id) ? " hidden" : "";
            string rout = match.IsRouting(unit.Id) ? " rout" : "";
            log.Write(
                "roster",
                $"P{unit.OwnerId + 1} {unit.Name} #{unit.Id.Value}{lead}{hidden}{rout} {Place(unit.Position)} HP {unit.Stats.Health} ATK {unit.Stats.Attack} DEF {unit.Stats.Defense} MOV {unit.Stats.Movement} RNG {unit.Stats.MinimumRange}-{unit.Stats.Range}");
        }

        foreach (Building building in OrderedBuildings(match))
        {
            log.Write("roster", $"P{building.OwnerId + 1} {building.Kind} #{building.Id.Value} {Place(building.Position)}");
        }
    }

    /// <summary>Writes the stance and the job of every unit that can still be ordered.</summary>
    public static void WriteJobs(DebugLog log, Match match, int ownerId)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(match);
        BattlePicture picture = BattlePlan.Look(match, ownerId);
        BattleIntent intent = picture.Intent;
        var jobs = new List<string>(picture.Assignments.Count);
        foreach (UnitAssignment assignment in picture.Assignments)
        {
            jobs.Add($"#{assignment.UnitId.Value} {assignment.Role} {Place(assignment.Goal)}");
        }

        string plan = jobs.Count == 0 ? "none" : string.Join(" | ", jobs);
        log.Write("jobs", $"T{match.TurnNumber} P{ownerId + 1} {intent.Doctrine} power {intent.OwnPower}/{intent.EnemyPower} {plan}");
    }

    /// <summary>Writes the order the commander chose, before the match applies it.</summary>
    public static string DescribeOrder(Match match, AiOrder order)
    {
        ArgumentNullException.ThrowIfNull(match);
        string actor = Name(match, order.ActorId);
        return order.Kind switch
        {
            AiOrderKind.AdvancePhase => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} AdvancePhase",
            AiOrderKind.Move => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} Move {actor} -> {(order.Destination is HexCoord destination ? Place(destination) : "?")}",
            AiOrderKind.Attack => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} Attack {actor} -> {Name(match, order.TargetId)}",
            AiOrderKind.DestroyBuilding => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} DestroyBuilding {actor} -> {BuildingName(match, order.TargetId)}",
            AiOrderKind.UseSkill => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} UseSkill {order.SkillId} {actor} -> {Name(match, order.TargetId)}",
            AiOrderKind.Ambush => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} Ambush {actor}",
            AiOrderKind.Finish => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} Finish {actor}",
            _ => $"T{match.TurnNumber} P{match.ActivePlayerIndex + 1} {match.Phase} {order.Kind}"
        };
    }

    internal static FieldView Capture(Match match)
    {
        return new FieldView(match);
    }

    private static string Place(HexCoord position)
    {
        return $"q{position.Q},r{position.R}";
    }

    private static string Name(Match match, EntityId? id)
    {
        if (id is not EntityId entity || match.FindUnit(entity) is not Unit unit)
        {
            return id is EntityId named ? $"#{named.Value}" : "#?";
        }

        return $"{unit.Name} #{unit.Id.Value}";
    }

    private static string BuildingName(Match match, EntityId? id)
    {
        if (id is not EntityId entity)
        {
            return "#?";
        }

        foreach (Building building in match.Buildings)
        {
            if (building.Id == entity)
            {
                return $"{building.Kind} #{building.Id.Value}";
            }
        }

        return $"#{entity.Value}";
    }

    private static List<Unit> OrderedUnits(Match match)
    {
        var units = new List<Unit>(match.Units);
        units.Sort(static (left, right) => left.Id.Value.CompareTo(right.Id.Value));
        return units;
    }

    private static List<Building> OrderedBuildings(Match match)
    {
        var buildings = new List<Building>(match.Buildings);
        buildings.Sort(static (left, right) => left.Id.Value.CompareTo(right.Id.Value));
        return buildings;
    }

    internal sealed class FieldView
    {
        private readonly Dictionary<int, UnitState> _units;
        private readonly Dictionary<int, string> _buildings;
        private readonly int _turn;
        private readonly TurnPhase _phase;

        public FieldView(Match match)
        {
            _turn = match.TurnNumber;
            _phase = match.Phase;
            _units = new Dictionary<int, UnitState>(match.Units.Count);
            foreach (Unit unit in match.Units)
            {
                _units[unit.Id.Value] = new UnitState(unit.Name, unit.Position, unit.Stats.Health, unit.IsAlive);
            }

            _buildings = new Dictionary<int, string>(match.Buildings.Count);
            foreach (Building building in match.Buildings)
            {
                _buildings[building.Id.Value] = building.Kind.ToString();
            }
        }

        public string Describe(Match after, AiOrder order)
        {
            var parts = new List<string>();
            if (_turn != after.TurnNumber || _phase != after.Phase)
            {
                parts.Add($"{_phase} -> {after.Phase} turn {after.TurnNumber}");
            }

            var seen = new HashSet<int>();
            foreach (Unit unit in after.Units)
            {
                seen.Add(unit.Id.Value);
                if (!_units.TryGetValue(unit.Id.Value, out UnitState before))
                {
                    continue;
                }

                if (before.Position != unit.Position)
                {
                    parts.Add($"{unit.Name} #{unit.Id.Value} {Place(before.Position)} -> {Place(unit.Position)}");
                }

                if (before.Health != unit.Stats.Health)
                {
                    parts.Add($"{unit.Name} #{unit.Id.Value} HP {before.Health} -> {unit.Stats.Health}");
                }
            }

            var missingUnits = new List<int>();
            foreach ((int id, UnitState before) in _units)
            {
                if (!seen.Contains(id) && before.Alive)
                {
                    missingUnits.Add(id);
                }
            }

            missingUnits.Sort();
            foreach (int id in missingUnits)
            {
                UnitState before = _units[id];
                parts.Add($"{before.Name} #{id} defeated");
            }

            var missingBuildings = new List<int>();
            foreach ((int id, string _) in _buildings)
            {
                bool standing = false;
                foreach (Building building in after.Buildings)
                {
                    if (building.Id.Value == id)
                    {
                        standing = true;
                        break;
                    }
                }

                if (!standing)
                {
                    missingBuildings.Add(id);
                }
            }

            missingBuildings.Sort();
            foreach (int id in missingBuildings)
            {
                parts.Add($"{_buildings[id]} #{id} destroyed");
            }

            if (parts.Count == 0)
            {
                parts.Add(order.Kind switch
                {
                    AiOrderKind.Finish => $"{Name(after, order.ActorId)} finished",
                    AiOrderKind.Ambush => $"{Name(after, order.ActorId)} hidden",
                    AiOrderKind.UseSkill => $"skill {order.SkillId}",
                    _ => "accepted"
                });
            }

            return string.Join("; ", parts);
        }

        private readonly record struct UnitState(string Name, HexCoord Position, int Health, bool Alive);
    }
}
