using Strategy.Client.Battlefield;
using Strategy.Core.Actions;
using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Client.Scenes;

/// <summary>What a battlefield click is asking the match to do.</summary>
public enum BattlefieldVerb
{
    /// <summary>Select the unit on the hex, or clear the selection when the hex is empty.</summary>
    Select,

    /// <summary>Spend one movement charge authorized by the match.</summary>
    Move,

    /// <summary>Spend one attack charge authorized by the match.</summary>
    Attack,

    /// <summary>Use one skill the selected unit already knows.</summary>
    UseSkill
}

/// <summary>A command the scene may send. The match still accepts or rejects it.</summary>
public readonly record struct BattlefieldAction(
    BattlefieldVerb Verb,
    EntityId? ActorId,
    HexCoord Tile,
    EntityId? TargetId,
    string? SkillId)
{
    /// <summary>Selection of the unit on <paramref name="tile"/>, or an empty hex.</summary>
    public static BattlefieldAction SelectTile(HexCoord tile, EntityId? occupantId)
    {
        return new BattlefieldAction(BattlefieldVerb.Select, occupantId, tile, occupantId, null);
    }
}

/// <summary>
/// Turns a selected unit and a hex into a match command.
/// Availability comes from the match: phase, owner, charges, range, and reach.
/// </summary>
public static class BattlefieldCommands
{
    /// <summary>The owner commanded by clicks. Other owners are left to the commander.</summary>
    public const int PlayerOwner = BattlefieldSession.PlayerOwner;

    /// <summary>True when this living unit belongs to the player at the keyboard.</summary>
    public static bool IsPlayerUnit(Match match, Unit unit)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(unit);
        return unit.IsAlive && unit.OwnerId == PlayerOwner;
    }

    /// <summary>True when the player may order this unit during their side's action window.</summary>
    public static bool CanCommand(Match match, Unit unit)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(unit);
        return !match.IsComplete
            && match.Phase == TurnPhase.Action
            && IsPlayerUnit(match, unit)
            && match.SideIsActive(unit.OwnerId)
            && !match.IsRouting(unit.Id);
    }

    /// <summary>Finishes the unit's normal activation when the player may order that unit.</summary>
    public static bool TryFinish(Match match, EntityId unitId)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (match.FindUnit(unitId) is not Unit unit || !CanCommand(match, unit))
        {
            return false;
        }

        return match.TryFinishActivation(unitId);
    }

    /// <summary>Skill at a zero-based index, or null when the index is outside the unit's list.</summary>
    public static Skill? SkillAt(Unit unit, int index)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (index < 0 || index >= unit.Skills.Count)
        {
            return null;
        }

        return unit.Skills[index];
    }

    /// <summary>
    /// Chooses select, move, attack, or skill use for one click.
    /// An armed skill is offered only when the clicked unit is inside that skill's range.
    /// Movement is offered only for an empty hex the match can already reach.
    /// An attack is offered against an enemy unit, or against any enemy building, when the match still has an attack charge and the target is in range.
    /// </summary>
    public static BattlefieldAction Interpret(Match match, EntityId? selectedUnitId, int skillIndex, HexCoord tile)
    {
        ArgumentNullException.ThrowIfNull(match);
        Unit? occupant = match.FindUnitAt(tile);
        if (occupant is not null && !match.IsVisibleTo(occupant.Id, match.ActivePlayerIndex))
        {
            occupant = null;
        }
        if (selectedUnitId is EntityId actorId
            && match.FindUnit(actorId) is Unit actor
            && CanCommand(match, actor))
        {
            if (SkillAt(actor, skillIndex) is Skill skill
                && SkillTargetFor(match, actor, skill, occupant) is Unit skillTarget)
            {
                return new BattlefieldAction(BattlefieldVerb.UseSkill, actor.Id, tile, skillTarget.Id, skill.Id);
            }

            if (occupant is Unit defender
                && defender.Id != actor.Id
                && defender.IsAlive
                && match.HasAttackAction(actor.Id)
                && match.IsWithinAttackRange(actor.Id, defender.Position))
            {
                return new BattlefieldAction(BattlefieldVerb.Attack, actor.Id, tile, defender.Id, null);
            }

            if (occupant is null
                && match.FindBuildingAt(tile) is Building building
                && !match.SameSide(building.OwnerId, actor.OwnerId)
                && match.HasAttackAction(actor.Id)
                && match.IsWithinAttackRange(actor.Id, building.Position))
            {
                return new BattlefieldAction(BattlefieldVerb.Attack, actor.Id, tile, building.Id, null);
            }

            if (occupant is null)
            {
                foreach (HexCoord reachable in match.GetReachableTiles(actor.Id))
                {
                    if (reachable == tile)
                    {
                        return new BattlefieldAction(BattlefieldVerb.Move, actor.Id, tile, null, null);
                    }
                }
            }
        }

        return BattlefieldAction.SelectTile(tile, occupant?.Id);
    }

    /// <summary>One line of authoritative action state for the selected unit.</summary>
    public static string DescribeActions(Match match, Unit unit, int skillIndex)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(unit);
        string activation = match.IsNormalActivationComplete(unit.Id) ? "DONE" : "OPEN";
        int moves = match.GetAvailableActions(unit.Id, UnitActionKind.Movement);
        int attacks = match.GetAvailableActions(unit.Id, UnitActionKind.Attack);
        Skill? skill = SkillAt(unit, skillIndex);
        string armed = skill is null ? "NONE" : skill.Name;
        string charged = match.GetChargedActiveSkill(unit.Id) ?? "NONE";
        string ambush = match.IsAmbushing(unit.Id) ? $"  AMBUSH {match.GetAmbushRounds(unit.Id)}" : "";
        return $"ACT {activation}  MV {moves}  ATKACT {attacks}  PTS {match.GetRemainingMovement(unit.Id)}  SKILL {armed}  CHARGE {charged}{ambush}";
    }

    /// <summary>
    /// The unit a click can give to this skill, or null when the click is not a skill use.
    /// An active skill aims the general's active skill. A passive skill is not cast.
    /// </summary>
    private static Unit? SkillTargetFor(Match match, Unit actor, Skill skill, Unit? occupant)
    {
        if (skill.Kind == SkillKind.Passive || occupant is not Unit skillTarget || !skillTarget.IsAlive)
        {
            return null;
        }

        Skill aimed = skill;
        if (skill.Kind == SkillKind.Active)
        {
            if (actor.General?.ActiveSkill is not Skill generalSkill)
            {
                return null;
            }

            aimed = generalSkill;
        }

        if (!match.IsWithinSkillRange(actor.Id, aimed, skillTarget.Position))
        {
            return null;
        }

        bool ally = match.SameSide(skillTarget.OwnerId, actor.OwnerId);
        return aimed.Target switch
        {
            SkillTarget.Self => skillTarget.Id == actor.Id ? skillTarget : null,
            SkillTarget.SingleAlly => ally ? skillTarget : null,
            SkillTarget.SingleEnemy => ally ? null : skillTarget,
            SkillTarget.Area => ally ? skillTarget : null,
            _ => null
        };
    }
}
