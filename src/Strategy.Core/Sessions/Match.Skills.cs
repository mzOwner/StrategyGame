using Strategy.Core.Actions;
using Strategy.Core.Buildings;
using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Rules;
using Strategy.Core.Skills;
using Strategy.Core.Stats;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Sessions;

// Skill use, rage, cooldowns, and charged attacks.
public sealed partial class Match
{
    /// <summary>
    /// Uses a skill the caster knows. A stunned caster is rejected. A passive skill is rejected.
    /// An active skill has no cooldown. It requires a full rage gauge and a general who has an active skill.
    /// The general's active skill resolves on <paramref name="targetId"/> immediately and is spent at that moment.
    /// The rage gauge empties, and the unit's active skill stays charged for a later attack in this window.
    /// The next attack spends that charge and deals the skill's attack percent.
    /// A charge still waiting when the owner's side ends its window is spent there. It does not enter the next window.
    /// A targeted skill checks range, cooldown, resource, action cost, and activation limits first.
    /// A targeted skill with power requires a full rage gauge and empties it, then deals or heals its own power.
    /// Power that defeats an enemy pays the same experience as a strike.
    /// A rejected use changes nothing. An accepted targeted use spends only <see cref="Skill.Cost"/>, starts the cooldown,
    /// attaches the skill effect when it has one, and gives that skill's grants to its recipients.
    /// Spending an attack charge here is a cost, not an attack, so it does not complete normal activation.
    /// The player's turn does not end.
    /// A hidden enemy cannot be the chosen target. An area skill still includes a hidden unit standing in its range.
    /// </summary>
    public bool TryUseSkill(EntityId casterId, string skillId, EntityId targetId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skillId);
        Unit? caster = FindUnit(casterId);
        Unit? target = FindUnit(targetId);
        if (caster is null || target is null || !caster.IsAlive || !target.IsAlive || IsStunned(caster) || IsRouting(caster.Id))
        {
            return false;
        }

        if (!SameSide(target.OwnerId, caster.OwnerId) && !IsVisibleTo(target.Id, caster.OwnerId))
        {
            return false;
        }

        Skill? skill = null;
        foreach (Skill known in caster.Skills)
        {
            if (known.Id == skillId)
            {
                skill = known;
                break;
            }
        }

        if (skill is null || skill.Kind == SkillKind.Passive || GetSkillCooldown(caster.Id, skill.Id) > 0)
        {
            return false;
        }

        if (skill.Kind == SkillKind.Active)
        {
            return TryActivateActiveSkill(caster, skill, target);
        }

        if (skill.Power > 0 && !IsRageFull(caster))
        {
            return false;
        }

        if (skill.RequiresOpenActivation && _normalActivationComplete.Contains(caster.Id))
        {
            return false;
        }

        if (skill.Cost.Resource > GetResource(caster.Id))
        {
            return false;
        }

        if (!IsLegalSkillFocus(skill, caster, target))
        {
            return false;
        }

        if (GetAvailableActions(caster.Id, UnitActionKind.Movement) < skill.Cost.MovementActions
            || GetAvailableActions(caster.Id, UnitActionKind.Attack) < skill.Cost.AttackActions)
        {
            return false;
        }

        List<Unit> recipients = SkillRecipients(skill, caster, target);
        if (recipients.Count == 0)
        {
            return false;
        }

        Consume(caster.Id, UnitActionKind.Movement, skill.Cost.MovementActions);
        Consume(caster.Id, UnitActionKind.Attack, skill.Cost.AttackActions);
        if (skill.Cost.Resource > 0)
        {
            _resource[caster.Id] = GetResource(caster.Id) - skill.Cost.Resource;
        }

        ApplySkillPayload(caster, skill, recipients);

        if (skill.Power > 0)
        {
            _rage[caster.Id] = 0;
        }

        if (skill.CooldownTurns > 0)
        {
            _skillCooldowns[(caster.Id, skill.Id)] = skill.CooldownTurns;
        }

        ApplyTrigger(ActivationTrigger.AbilityActivation, caster.OwnerId, [caster]);
        foreach (Unit recipient in recipients)
        {
            if (recipient.Id != caster.Id)
            {
                ApplyTrigger(ActivationTrigger.AbilityActivation, recipient.OwnerId, [recipient]);
            }
        }

        ReleaseDefeated();
        DropBrokenAmbush();
        return true;
    }

    /// <summary>
    /// Spends a full rage gauge on <paramref name="skill"/>. The general's active skill resolves and is consumed immediately.
    /// <paramref name="skill"/> is loaded for the caster's next attack in this window and is not resolved here.
    /// </summary>
    private bool TryActivateActiveSkill(Unit caster, Skill skill, Unit target)
    {
        if (!IsRageFull(caster) || _chargedActiveSkills.ContainsKey(caster.Id) || caster.General is not General general)
        {
            return false;
        }

        Skill? generalSkill = general.ActiveSkill;
        if (generalSkill is null || !IsLegalSkillFocus(generalSkill, caster, target))
        {
            return false;
        }

        List<Unit> recipients = SkillRecipients(generalSkill, caster, target);
        if (recipients.Count == 0)
        {
            return false;
        }

        ApplySkillPayload(caster, generalSkill, recipients);
        _chargedActiveSkills[caster.Id] = skill.Id;
        _rage[caster.Id] = 0;
        ApplyTrigger(ActivationTrigger.AbilityActivation, caster.OwnerId, [caster]);
        foreach (Unit recipient in recipients)
        {
            if (recipient.Id != caster.Id)
            {
                ApplyTrigger(ActivationTrigger.AbilityActivation, recipient.OwnerId, [recipient]);
            }
        }

        ReleaseDefeated();
        DropBrokenAmbush();
        return true;
    }

    /// <summary>
    /// Attack-damage percent from the charged active skill. 100 when nothing is charged.
    /// The attack that spends the charge deals this percent of its normal damage.
    /// </summary>
    private int ChargedAttackPercent(Unit attacker)
    {
        if (!_chargedActiveSkills.TryGetValue(attacker.Id, out string? skillId))
        {
            return 100;
        }

        foreach (Skill known in attacker.Skills)
        {
            if (known.Id == skillId && known.Kind == SkillKind.Active)
            {
                return known.AttackPercent;
            }
        }

        return 100;
    }

    /// <summary>
    /// Spends a charged active skill without applying a second hit.
    /// Its attack percent was already used by the strike.
    /// </summary>
    private void SpendChargedSkill(Unit attacker)
    {
        if (!_chargedActiveSkills.Remove(attacker.Id))
        {
            return;
        }

        ApplyTrigger(ActivationTrigger.AbilityActivation, attacker.OwnerId, [attacker]);
    }

    private void ApplySkillPayload(Unit caster, Skill skill, IReadOnlyList<Unit> recipients)
    {
        ActionGrantSource source = ActionGrantSource.Skill(skill.Id, caster.Id);
        foreach (Unit recipient in recipients)
        {
            foreach (ActionGrantSpec spec in skill.Grants)
            {
                AddGrant(recipient.Id, WaitingForThisWindow(spec), source);
            }

            if (skill.Effect is not null)
            {
                _effects.Apply(recipient.Id, skill.Effect);
            }

            if (skill.Power <= 0)
            {
                continue;
            }

            if (SameSide(recipient.OwnerId, caster.OwnerId))
            {
                recipient.Heal(skill.Power);
            }
            else
            {
                recipient.ApplyDamage(skill.Power);
                if (!recipient.IsAlive)
                {
                    AwardDefeat(caster, recipient);
                }
            }
        }
    }

    private static List<EffectDefinition> PassiveEffects(Unit unit)
    {
        var effects = new List<EffectDefinition>();
        CollectPassiveEffects(unit.Skills, effects);
        return effects;
    }

    private static void CollectPassiveEffects(IReadOnlyList<Skill> skills, List<EffectDefinition> effects)
    {
        foreach (Skill skill in skills)
        {
            if (skill.Kind == SkillKind.Passive && skill.Effect is EffectDefinition effect)
            {
                effects.Add(effect);
            }
        }
    }

    /// <summary>
    /// A unit skill's extra action waits in this window only.
    /// The side's end spends whatever is left, including a charge marked to last longer.
    /// </summary>
    private static ActionGrantSpec WaitingForThisWindow(ActionGrantSpec spec)
    {
        return new ActionGrantSpec(
            spec.Action,
            spec.Count,
            spec.SurvivesNormalCompletion,
            ActionExpiration.CurrentOwnerTurnEnd,
            spec.Restriction);
    }

    private void ClearChargedSkills(int playerIndex)
    {
        var spent = new List<EntityId>();
        foreach (KeyValuePair<EntityId, string> entry in _chargedActiveSkills)
        {
            if (FindUnit(entry.Key) is Unit unit && unit.OwnerId == playerIndex)
            {
                spent.Add(entry.Key);
            }
        }

        foreach (EntityId unitId in spent)
        {
            _chargedActiveSkills.Remove(unitId);
        }
    }

    /// <summary>The active skill charged for this unit, or null when none is waiting on an attack.</summary>
    public string? GetChargedActiveSkill(EntityId unitId)
    {
        RequireUnit(unitId);
        return _chargedActiveSkills.TryGetValue(unitId, out string? skillId) ? skillId : null;
    }

    /// <summary>Owner turns that must still begin before this skill can be used again. Zero means it is ready.</summary>
    public int GetSkillCooldown(EntityId unitId, string skillId)
    {
        RequireUnit(unitId);
        ArgumentException.ThrowIfNullOrWhiteSpace(skillId);
        return _skillCooldowns.TryGetValue((unitId, skillId), out int remaining) ? remaining : 0;
    }

    /// <summary>
    /// True when <paramref name="target"/> is on the map and within <paramref name="skill"/> range.
    /// A skill range of zero contains only the unit's own hex.
    /// </summary>
    public bool IsWithinSkillRange(EntityId unitId, Skill skill, HexCoord target)
    {
        ArgumentNullException.ThrowIfNull(skill);
        Unit unit = RequireUnit(unitId);
        return Map.Contains(target) && MovementRules.IsWithinRange(unit.Position, target, skill.Range);
    }

    /// <summary>Rage stored for this unit. Zero when the unit has none yet.</summary>
    public int GetRage(EntityId unitId)
    {
        RequireUnit(unitId);
        return _rage.TryGetValue(unitId, out int current) ? current : 0;
    }

    /// <summary>Rage this unit can hold. Zero when no general is assigned. Otherwise the general's level.</summary>
    public int GetRageCapacity(EntityId unitId)
    {
        return RequireUnit(unitId).General?.Level ?? 0;
    }

    /// <summary>True when rage has reached the general's level.</summary>
    private bool IsRageFull(Unit unit)
    {
        int capacity = unit.General?.Level ?? 0;
        return capacity > 0 && GetRage(unit.Id) >= capacity;
    }

    /// <summary>
    /// Adds one fill toward the general's level. The gain is the unit's rage curve, and at least one when mental is above zero.
    /// A unit with no general does not fill.
    /// </summary>
    private void FillRage(Unit unit)
    {
        int capacity = unit.General?.Level ?? 0;
        if (capacity <= 0 || !unit.IsAlive)
        {
            return;
        }

        int mental = unit.BattleStats is null
            ? unit.General?.Mental ?? 0
            : GetStatBreakdown(unit.Id).Effective.Mental;
        int current = GetRage(unit.Id);
        _rage[unit.Id] = Math.Min(capacity, RuleLimits.SaturatingAdd(current, CombatFormulas.RageFill(mental)));
    }

    private void ClearCooldowns(EntityId unitId)
    {
        var keys = new List<(EntityId Unit, string Skill)>();
        foreach ((EntityId Unit, string Skill) key in _skillCooldowns.Keys)
        {
            if (key.Unit == unitId)
            {
                keys.Add(key);
            }
        }

        foreach ((EntityId Unit, string Skill) key in keys)
        {
            _skillCooldowns.Remove(key);
        }
    }

    private void DecrementCooldowns(int playerIndex)
    {
        var ready = new List<(EntityId Unit, string Skill)>();
        foreach (KeyValuePair<(EntityId Unit, string Skill), int> entry in _skillCooldowns)
        {
            if (FindUnit(entry.Key.Unit) is not Unit unit || unit.OwnerId != playerIndex)
            {
                continue;
            }

            int remaining = entry.Value - 1;
            if (remaining <= 0)
            {
                ready.Add(entry.Key);
            }
            else
            {
                _skillCooldowns[entry.Key] = remaining;
            }
        }

        foreach ((EntityId Unit, string Skill) key in ready)
        {
            _skillCooldowns.Remove(key);
        }
    }

    private bool IsLegalSkillFocus(Skill skill, Unit caster, Unit target)
    {
        if (!Map.Contains(caster.Position) || !Map.Contains(target.Position))
        {
            return false;
        }

        if (!MovementRules.IsWithinRange(caster.Position, target.Position, skill.Range))
        {
            return false;
        }

        return skill.Target switch
        {
            SkillTarget.Self => target.Id == caster.Id,
            SkillTarget.SingleAlly => SameSide(target.OwnerId, caster.OwnerId),
            SkillTarget.SingleEnemy => !SameSide(target.OwnerId, caster.OwnerId),
            SkillTarget.Area => SameSide(target.OwnerId, caster.OwnerId),
            _ => false
        };
    }

    private List<Unit> SkillRecipients(Skill skill, Unit caster, Unit focus)
    {
        if (skill.Target != SkillTarget.Area)
        {
            return [focus];
        }

        var recipients = new List<Unit>();
        foreach (Unit unit in _units)
        {
            if (!unit.IsAlive)
            {
                continue;
            }

            if (MovementRules.IsWithinRange(caster.Position, unit.Position, skill.Range))
            {
                recipients.Add(unit);
            }
        }

        return recipients;
    }
}
