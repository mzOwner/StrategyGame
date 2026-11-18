namespace Strategy.Core.Skills;

/// <summary>How a skill enters a battle.</summary>
public enum SkillKind
{
    /// <summary>
    /// Used on a chosen target. Its cost and cooldown apply at that moment.
    /// This is not part of a unit or general loadout.
    /// </summary>
    Targeted = 0,

    /// <summary>
    /// One rage skill. It has no cooldown. A full rage gauge activates the general's active skill
    /// and charges this skill until the unit attacks or the owner's turn ends.
    /// The attack that spends it deals <see cref="Skill.AttackPercent"/> of its normal damage.
    /// </summary>
    Active,

    /// <summary>
    /// Standing skill. A unit passive attaches its effect when the unit enters.
    /// A general passive grants its stat bonuses for the whole battle and does not take an action.
    /// </summary>
    Passive
}
