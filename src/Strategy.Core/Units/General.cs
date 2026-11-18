using Strategy.Core.Entities;
using Strategy.Core.Skills;

namespace Strategy.Core.Units;

/// <summary>
/// A commander. Mental is an integer above zero. Unit attributes do not carry that value.
/// Other attributes default to zero and are added into a unit's base stats at battle initialization.
/// </summary>
public sealed class General : Entity
{
    private readonly List<Skill> _skills = [];
    /// <summary>
    /// Creates a general. Mental and level must be above zero. Other attributes cannot be negative.
    /// Level is the rage capacity of a unit this general commands.
    /// </summary>
    public General(EntityId id, string name, int ownerId, int mental, GeneralAttributes attributes = default, int level = 1)
        : base(id, name)
    {
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (mental < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(mental), mental, "General mental must be above zero.");
        }

        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "General level must be above zero.");
        }

        attributes.Validate();
        OwnerId = ownerId;
        Mental = mental;
        Level = level;
        Attributes = attributes;
    }

    /// <summary>Zero-based index of the player that controls the general.</summary>
    public int OwnerId { get; }

    /// <summary>Mental points contributed to battle mental. Unit attributes are not added to this.</summary>
    public int Mental { get; }

    /// <summary>Rage capacity of a unit this general commands. Higher levels hold more rage.</summary>
    public int Level { get; }

    /// <summary>Health, damage, defense, accuracy, evasion, movement, and critical added to a unit's base.</summary>
    public GeneralAttributes Attributes { get; }

    /// <summary>Skills known by the general. A battle general has one active skill and five passive skills.</summary>
    public IReadOnlyList<Skill> Skills => _skills;

    /// <summary>The general's active skill, or null when none has been learned.</summary>
    public Skill? ActiveSkill
    {
        get
        {
            foreach (Skill skill in _skills)
            {
                if (skill.Kind == SkillKind.Active)
                {
                    return skill;
                }
            }

            return null;
        }
    }

    /// <summary>Teaches a skill. A general cannot learn the same skill twice.</summary>
    public void Learn(Skill skill)
    {
        ArgumentNullException.ThrowIfNull(skill);
        if (_skills.Any(existing => existing.Id == skill.Id))
        {
            throw new InvalidOperationException($"The general already knows '{skill.Id}'.");
        }

        _skills.Add(skill);
    }
}
