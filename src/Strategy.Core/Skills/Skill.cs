using Strategy.Core.Actions;
using Strategy.Core.Effects;
using Strategy.Core.Rules;
using Strategy.Core.Stats;

namespace Strategy.Core.Skills;

/// <summary>Immutable skill definition loaded from content.</summary>
public sealed class Skill
{
    /// <summary>
    /// Creates a skill. Power, range, and cooldown cannot be negative.
    /// <paramref name="cost"/> defaults to nothing, so using the skill does not spend movement or attack.
    /// <paramref name="grants"/> are applied to the skill's recipients when the match accepts the use.
    /// </summary>
    public Skill(
        string id,
        string name,
        SkillTarget target,
        int power,
        int range,
        int cooldownTurns,
        EffectDefinition? effect,
        SkillCost cost = default,
        IReadOnlyList<ActionGrantSpec>? grants = null,
        bool requiresOpenActivation = false,
        bool preventsCounterattack = false,
        bool preventsPassage = false,
        SkillKind kind = SkillKind.Targeted,
        int attackPercent = 100,
        IReadOnlyList<StatModifier>? bonuses = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (power < 0 || power > RuleLimits.MaxSkillPower)
        {
            throw new ArgumentOutOfRangeException(nameof(power), power, $"Power must be from 0 through {RuleLimits.MaxSkillPower}.");
        }

        if (range < 0 || range > RuleLimits.MaxRange)
        {
            throw new ArgumentOutOfRangeException(nameof(range), range, $"Range must be from 0 through {RuleLimits.MaxRange}.");
        }

        if (cooldownTurns < 0 || cooldownTurns > GameRules.TurnCap)
        {
            throw new ArgumentOutOfRangeException(nameof(cooldownTurns), cooldownTurns, $"Cooldown must be from 0 through {GameRules.TurnCap}.");
        }

        if (!Enum.IsDefined(target))
        {
            throw new ArgumentOutOfRangeException(nameof(target), target, "Skill target is not defined.");
        }

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Skill kind is not defined.");
        }

        if (attackPercent < 0 || attackPercent > RuleLimits.MaxAttackPercent)
        {
            throw new ArgumentOutOfRangeException(nameof(attackPercent), attackPercent, $"Attack percent must be from 0 through {RuleLimits.MaxAttackPercent}.");
        }

        Id = id;
        Name = name;
        Target = target;
        Power = power;
        Range = range;
        CooldownTurns = cooldownTurns;
        Effect = effect;
        Cost = cost;
        RequiresOpenActivation = requiresOpenActivation;
        PreventsCounterattack = preventsCounterattack;
        PreventsPassage = preventsPassage;
        Kind = kind;
        AttackPercent = attackPercent;
        if (bonuses is null || bonuses.Count == 0)
        {
            Bonuses = [];
        }
        else
        {
            var bonusCopy = new StatModifier[bonuses.Count];
            for (int index = 0; index < bonuses.Count; index++)
            {
                StatModifier bonus = bonuses[index];
                bonus.Validate();
                bonusCopy[index] = bonus;
            }

            Bonuses = bonusCopy;
        }

        if (grants is null || grants.Count == 0)
        {
            Grants = [];
            return;
        }

        var copy = new ActionGrantSpec[grants.Count];
        for (int index = 0; index < grants.Count; index++)
        {
            copy[index] = grants[index] ?? throw new ArgumentException("A skill grant cannot be null.", nameof(grants));
        }

        Grants = copy;
    }

    /// <summary>Content id.</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Legal targets.</summary>
    public SkillTarget Target { get; }

    /// <summary>Damage or healing contribution when the skill is resolved. Zero is valid for a buff.</summary>
    public int Power { get; }

    /// <summary>Reach in tiles.</summary>
    public int Range { get; }

    /// <summary>Turns that must pass before the skill can be used again. Zero means no cooldown. Active skills do not use it.</summary>
    public int CooldownTurns { get; }

    /// <summary>Whether this skill is targeted, active, or passive.</summary>
    public SkillKind Kind { get; }

    /// <summary>
    /// Percent of normal attack damage dealt by the attack that spends this skill.
    /// 100 leaves the attack unchanged. 140 deals 140 percent of that attack's damage.
    /// </summary>
    public int AttackPercent { get; }

    /// <summary>
    /// Standing stat grants. A general's passive skills contribute these for the whole battle.
    /// They do not require an action and are not an effect on the turn clock.
    /// </summary>
    public IReadOnlyList<StatModifier> Bonuses { get; }

    /// <summary>Effect applied when the skill resolves, or null when the skill has no effect payload.</summary>
    public EffectDefinition? Effect { get; }

    /// <summary>Movement, attack, and resource the caster spends. Zero does not spend that part.</summary>
    public SkillCost Cost { get; }

    /// <summary>Action charges given to the skill's recipients. Empty when the skill grants nothing.</summary>
    public IReadOnlyList<ActionGrantSpec> Grants { get; }

    /// <summary>
    /// True when the caster can use the skill only while their own normal activation is still open.
    /// A false value lets the skill be used after the caster has attacked or finished.
    /// </summary>
    public bool RequiresOpenActivation { get; }

    /// <summary>
    /// True when a unit that knows this skill cannot counterattack.
    /// A false value leaves that unit's counterattacks available.
    /// </summary>
    public bool PreventsCounterattack { get; }

    /// <summary>
    /// True when a unit that knows this skill cannot pass through enemy hexes while hidden.
    /// A false value leaves that passage available during ambush.
    /// </summary>
    public bool PreventsPassage { get; }
}
