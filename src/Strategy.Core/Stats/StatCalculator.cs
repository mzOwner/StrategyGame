using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Items;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Core.Stats;

/// <summary>
/// Central stat calculation. Base stats and maximum HP are fixed at battle initialization.
/// Dynamic layers are derived when asked and are never written back onto the unit's attributes.
/// Terrain contributions use the base stat in the combat curve, so a configured bonus still shrinks as that base stat grows.
/// A stat penalty percent removes that percent of the base damage, defense, accuracy, evasion, and critical.
/// The percent rounds to the nearest point and does not change morale or movement.
/// The stored terrain layer is that contribution, which keeps effective equal to base plus modifiers.
/// Morale takes its percentage from base stats. Position steps are morale and are not debuffs.
/// </summary>
public static class StatCalculator
{
    /// <summary>
    /// Base stats for <paramref name="unit"/>.
        /// Damage, defense, accuracy, evasion, movement, and critical add the unit, the general, items,
        /// and the general's passive skill bonuses. Those bonuses do not depend on an action.
        /// Mental adds the general and item mental bonuses only.
    /// </summary>
    public static StatVector CalculateBase(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        GeneralAttributes general = unit.General?.Attributes ?? default;
        int damage = general.Damage;
        int defense = general.Defense;
        int accuracy = general.Accuracy;
        int evasion = general.Evasion;
        int movement = general.Movement;
        int critical = general.Critical;
        int mental = unit.General?.Mental ?? 0;

        foreach (Item item in unit.Items)
        {
            damage = RuleLimits.SaturatingAdd(damage, item.AttackBonus);
            defense = RuleLimits.SaturatingAdd(defense, item.DefenseBonus);
            accuracy = RuleLimits.SaturatingAdd(accuracy, item.AccuracyBonus);
            evasion = RuleLimits.SaturatingAdd(evasion, item.EvasionBonus);
            movement = RuleLimits.SaturatingAdd(movement, item.MovementBonus);
            critical = RuleLimits.SaturatingAdd(critical, item.CriticalBonus);
            mental = RuleLimits.SaturatingAdd(mental, item.MentalBonus);
        }

        StatVector passiveBonuses = GeneralPassiveBonuses(unit);
        damage = RuleLimits.SaturatingAdd(damage, passiveBonuses.Damage);
        defense = RuleLimits.SaturatingAdd(defense, passiveBonuses.Defense);
        accuracy = RuleLimits.SaturatingAdd(accuracy, passiveBonuses.Accuracy);
        evasion = RuleLimits.SaturatingAdd(evasion, passiveBonuses.Evasion);
        movement = RuleLimits.SaturatingAdd(movement, passiveBonuses.Movement);
        critical = RuleLimits.SaturatingAdd(critical, passiveBonuses.Critical);
        mental = RuleLimits.SaturatingAdd(mental, passiveBonuses.Mental);

        return new StatVector(
            RuleLimits.SaturatingAdd(unit.Stats.Attack, damage),
            RuleLimits.SaturatingAdd(unit.Stats.Defense, defense),
            RuleLimits.SaturatingAdd(unit.Stats.Accuracy, accuracy),
            RuleLimits.SaturatingAdd(unit.Stats.Evasion, evasion),
            RuleLimits.SaturatingAdd(unit.Stats.Movement, movement),
            RuleLimits.SaturatingAdd(unit.Stats.Critical, critical),
            mental);
    }

    /// <summary>
    /// Maximum HP for battle initialization on <paramref name="occupied"/>.
    /// Unit HP, general HP, item HP, and conditional passive HP bonuses are included.
    /// Buffs, terrain, and morale are not.
    /// </summary>
    public static int CalculateMaximumHealth(Unit unit, EffectSystem effects, TerrainType occupied)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(effects);
        if (!Enum.IsDefined(occupied))
        {
            throw new ArgumentOutOfRangeException(nameof(occupied), occupied, "Terrain type is not defined.");
        }

        int total = unit.Stats.AttributeHealth;
        if (unit.General is General general)
        {
            total = RuleLimits.SaturatingAdd(total, general.Attributes.Health);
            foreach (Skill skill in general.Skills)
            {
                if (skill.Kind != SkillKind.Passive)
                {
                    continue;
                }

                foreach (StatModifier bonus in skill.Bonuses)
                {
                    if (bonus.Stat == StatId.MaximumHealth)
                    {
                        total = RuleLimits.SaturatingAdd(total, bonus.Amount);
                    }
                }
            }
        }

        foreach (Item item in unit.Items)
        {
            total = RuleLimits.SaturatingAdd(total, item.HealthBonus);
        }

        foreach (AppliedEffect effect in effects.GetEffects(unit.Id))
        {
            if (effect.Definition.StatModifier is not StatModifier modifier
                || modifier.Stat != StatId.MaximumHealth
                || !modifier.Applies(occupied)
                || ResolveLayer(effect, modifier) != ModifierLayer.Passive)
            {
                continue;
            }

            total = RuleLimits.SaturatingAdd(total, effect.ScaledStatAmount);
        }

        if (total < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(unit), total, "Maximum HP must be at least 1.");
        }

        return total;
    }

    /// <summary>
    /// Dynamic breakdown. <paramref name="frozenBase"/> and <paramref name="frozenMaximumHp"/> are the battle values.
    /// Null uses the live base and the unit's current maximum HP, which is the path outside a battle.
    /// </summary>
    public static StatBreakdown Evaluate(
        Unit unit,
        EffectSystem effects,
        TerrainModifier terrain,
        TerrainType? occupied,
        StatVector? frozenBase,
        int? frozenMaximumHp,
        int positionMorale = 0)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(effects);
        if (occupied is TerrainType terrainType && !Enum.IsDefined(terrainType))
        {
            throw new ArgumentOutOfRangeException(nameof(occupied), terrainType, "Terrain type is not defined.");
        }

        StatVector baseStats = frozenBase ?? CalculateBase(unit);
        int maximumHp = frozenMaximumHp ?? unit.Stats.MaxHealth;
        StatVector passive = default;
        StatVector buffs = default;
        StatVector debuffs = default;
        int moraleTotal = RuleLimits.SaturatingAdd(terrain.Morale, positionMorale);

        foreach (AppliedEffect effect in effects.GetEffects(unit.Id))
        {
            if (effect.Definition.StatModifier is StatModifier gate && !gate.Applies(occupied))
            {
                continue;
            }

            moraleTotal = RuleLimits.SaturatingAdd(moraleTotal, effect.Definition.MoraleBonus);
        }

        MoraleRank rank = MoraleRank.FromTotal(moraleTotal);
        StatVector moraleGrants = default;
        foreach (AppliedEffect effect in effects.GetEffects(unit.Id))
        {
            if (effect.Definition.StatModifier is not StatModifier modifier
                || !modifier.Applies(occupied)
                || modifier.Stat == StatId.MaximumHealth)
            {
                continue;
            }

            int amount = effect.ScaledStatAmount;
            switch (ResolveLayer(effect, modifier))
            {
                case ModifierLayer.Passive:
                    passive = passive.Add(modifier.Stat, amount);
                    break;
                case ModifierLayer.Morale:
                    moraleGrants = moraleGrants.Add(modifier.Stat, amount);
                    break;
                case ModifierLayer.Effect:
                    if (rank.ResistsDebuffs && amount < 0)
                    {
                        break;
                    }

                    AddBySign(ref buffs, ref debuffs, modifier.Stat, amount);
                    break;
                default:
                    throw new InvalidOperationException($"Modifier layer '{modifier.Layer}' is not applied.");
            }
        }

        AddBySign(ref buffs, ref debuffs, StatId.Defense, effects.GetMagnitude(unit.Id, EffectType.Mitigation));
        StatVector terrainMods = TerrainContributions(baseStats, terrain);
        StatVector morale = rank.Shift(baseStats) + moraleGrants;
        return new StatBreakdown(
            baseStats,
            maximumHp,
            unit.Stats.Health,
            passive,
            terrainMods,
            morale,
            buffs,
            debuffs,
            moraleTotal);
    }

    /// <summary>A positive amount is a buff. A negative amount is a debuff. Zero changes neither layer.</summary>
    private static void AddBySign(ref StatVector buffs, ref StatVector debuffs, StatId stat, int amount)
    {
        if (amount > 0)
        {
            buffs = buffs.Add(stat, amount);
        }
        else if (amount < 0)
        {
            debuffs = debuffs.Add(stat, amount);
        }
    }

    private static StatVector TerrainContributions(StatVector baseStats, TerrainModifier terrain)
    {
        int percent = terrain.StatPenaltyPercent;
        return new StatVector(
            Curve(baseStats.Damage, RuleLimits.SaturatingAdd(terrain.OutgoingDamage, terrain.Damage), percent),
            Curve(baseStats.Defense, RuleLimits.SaturatingAdd(terrain.Armor, terrain.Defense), percent),
            Curve(baseStats.Accuracy, terrain.Accuracy, percent),
            Curve(baseStats.Evasion, terrain.Evasion, percent),
            0,
            Curve(baseStats.Critical, terrain.Critical, percent),
            0);
    }

    private static int Curve(int stat, int bonus, int penaltyPercent)
    {
        int basis = Math.Max(0, stat);
        int curved = CombatFormulas.Condition(basis, bonus) - basis;
        if (penaltyPercent == 0)
        {
            return curved;
        }

        int penalty = CombatFormulas.Scale(basis, penaltyPercent);
        long result = (long)curved - penalty;
        if (result >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return result <= int.MinValue ? int.MinValue : (int)result;
    }

    /// <summary>
    /// Standing bonuses from the general's passive skills.
    /// They are part of the base and do not wait for an action or an effect tick.
    /// </summary>
    private static StatVector GeneralPassiveBonuses(Unit unit)
    {
        StatVector bonuses = default;
        if (unit.General is not General general)
        {
            return bonuses;
        }

        foreach (Skill skill in general.Skills)
        {
            if (skill.Kind != SkillKind.Passive)
            {
                continue;
            }

            foreach (StatModifier bonus in skill.Bonuses)
            {
                if (bonus.Stat == StatId.MaximumHealth)
                {
                    continue;
                }

                bonuses = bonuses.Add(bonus.Stat, bonus.Amount);
            }
        }

        return bonuses;
    }

    private static ModifierLayer ResolveLayer(AppliedEffect effect, StatModifier modifier)
    {
        if (modifier.Layer != ModifierLayer.Unspecified)
        {
            return modifier.Layer;
        }

        return effect.Definition.Type == EffectType.Passive
            ? ModifierLayer.Passive
            : ModifierLayer.Effect;
    }
}
