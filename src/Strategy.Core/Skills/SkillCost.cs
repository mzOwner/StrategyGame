using Strategy.Core.Rules;

namespace Strategy.Core.Skills;

/// <summary>
/// What the caster spends to use a skill.
/// Zero means that part of the cost is not required. A skill does not spend movement or attack unless its cost says so.
/// </summary>
public readonly record struct SkillCost
{
    /// <summary>Creates a cost. Each part is zero or greater.</summary>
    public SkillCost(int movementActions = 0, int attackActions = 0, int resource = 0)
    {
        Require(movementActions, nameof(movementActions), "Movement cost");
        Require(attackActions, nameof(attackActions), "Attack cost");
        Require(resource, nameof(resource), "Resource cost");

        MovementActions = movementActions;
        AttackActions = attackActions;
        Resource = resource;
    }

    /// <summary>A skill that spends nothing.</summary>
    public static SkillCost None => default;

    /// <summary>Movement charges the caster must spend. This is not a move.</summary>
    public int MovementActions { get; }

    /// <summary>Attack charges the caster must spend. This is not an attack and does not complete activation.</summary>
    public int AttackActions { get; }

    /// <summary>Resource the caster must have. Zero skips the resource check.</summary>
    public int Resource { get; }

    private static void Require(int value, string name, string label)
    {
        if (value < 0 || value > RuleLimits.MaxGrantCharges)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{label} must be from 0 through {RuleLimits.MaxGrantCharges}.");
        }
    }
}
