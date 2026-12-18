using System.Text.Json;
using Strategy.Ai.Expert;
using Strategy.Ai.Orders;
using Strategy.Ai.Plan;
using Strategy.Core.Buildings;
using Strategy.Core.Combat;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Ai.Command;

/// <summary>
/// The text a commander model reads before it proposes one order.
/// The staff list is the ranked output of the expert modules. The model may pick among those lines.
/// </summary>
internal static class BattleBriefing
{
    public const string SystemPrompt =
        """
        You are an expert commander for one side of a hex battle. Reply with one JSON object and no other text.
        Kinds: AdvancePhase, Move, Attack, DestroyBuilding, UseSkill, Ambush, Finish.
        Fields: kind, actorId, targetId, q, r, skillId. Omit fields the kind does not use.
        During Start or End the only kind is AdvancePhase. During Action, actorId must be your living unit.
        Move uses q and r. Attack and DestroyBuilding use targetId. UseSkill uses targetId and skillId.
        DestroyBuilding may target an enemy base, supply, tower, or wall.
        The staff list is the ranked legal play. Take a kill, the last enemy base, or a step that sets one of those up.
        Do not spend a unit on a counterattack or a tower shot that destroys it.
        Charge a rage skill only when that charge changes the attack into a kill or a safe trade.
        When two staff orders are close, you may take the second to open a flank, a forest, a hill, or a second threat.
        """;

    public static string Write(Match match, int ownerId)
    {
        FieldReading field = BattlePlan.Examine(match, ownerId);
        BattlePicture picture = field.Picture;
        var units = new List<object>();
        foreach (Unit unit in match.Units)
        {
            if (!unit.IsAlive)
            {
                continue;
            }

            CombatPreview preview = match.GetCombatPreview(unit.Id);
            units.Add(new
            {
                id = unit.Id.Value,
                owner = unit.OwnerId,
                q = unit.Position.Q,
                r = unit.Position.R,
                terrain = match.Map.Contains(unit.Position) ? match.Map.GetTile(unit.Position).Terrain.ToString() : "Plain",
                health = unit.Stats.Health,
                attack = preview.Attack,
                block = preview.Block,
                minimumRange = unit.Stats.MinimumRange,
                range = unit.Stats.Range,
                morale = preview.Morale,
                rage = preview.Rage,
                rageCapacity = preview.RageCapacity,
                lead = match.IsLead(unit.Id),
                ambush = match.IsAmbushing(unit.Id)
            });
        }

        var buildings = new List<object>();
        foreach (Building building in match.Buildings)
        {
            buildings.Add(new
            {
                id = building.Id.Value,
                owner = building.OwnerId,
                kind = building.Kind.ToString(),
                q = building.Position.Q,
                r = building.Position.R
            });
        }

        return JsonSerializer.Serialize(new
        {
            ownerId,
            turn = match.TurnNumber,
            phase = match.Phase.ToString(),
            priorityTargetId = picture.PriorityTargetId?.Value,
            doctrine = picture.Doctrine.ToString(),
            tiles = match.Map.Tiles.Select(tile => new
            {
                q = tile.Position.Q,
                r = tile.Position.R,
                terrain = tile.Terrain.ToString()
            }),
            assignments = picture.Assignments.Select(assignment => new
            {
                unitId = assignment.UnitId.Value,
                role = assignment.Role.ToString(),
                q = assignment.Goal.Q,
                r = assignment.Goal.R
            }),
            units,
            buildings,
            staff = match.Phase == TurnPhase.Action
                ? StaffChoice.Staff(ExpertOrders.Rank(match, field))
                    .Select(order => new
                    {
                        kind = order.Kind.ToString(),
                        actorId = order.ActorId?.Value,
                        targetId = order.TargetId?.Value,
                        q = order.Destination?.Q,
                        r = order.Destination?.R,
                        skillId = order.SkillId,
                        score = order.Score
                    })
                : null
        });
    }
}
