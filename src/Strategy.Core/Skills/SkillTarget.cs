namespace Strategy.Core.Skills;

/// <summary>Who a skill is allowed to select.</summary>
public enum SkillTarget
{
    /// <summary>The caster.</summary>
    Self,

    /// <summary>One enemy unit.</summary>
    SingleEnemy,

    /// <summary>One allied unit.</summary>
    SingleAlly,

    /// <summary>Every unit in the skill's area.</summary>
    Area
}
