using Strategy.Core.Entities;

namespace Strategy.Core.Actions;

/// <summary>Identifies the rule or skill that created a grant.</summary>
public readonly record struct ActionGrantSource(ActionGrantOrigin Origin, string? SkillId, EntityId? CasterId)
{
    /// <summary>The ordinary movement and attack allowance.</summary>
    public static ActionGrantSource NormalAllowance => new(ActionGrantOrigin.NormalAllowance, null, null);

    /// <summary>A grant produced by <paramref name="skillId"/> when <paramref name="casterId"/> used it.</summary>
    public static ActionGrantSource Skill(string skillId, EntityId casterId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skillId);
        return new ActionGrantSource(ActionGrantOrigin.Skill, skillId, casterId);
    }
}
