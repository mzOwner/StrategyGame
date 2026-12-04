using Strategy.Core.Entities;
using Strategy.Core.Rules;
using Strategy.Core.Skills;

namespace Strategy.Core.Units;

/// <summary>
/// A commander. Mental is an integer above zero. Unit attributes do not carry that value.
/// Other attributes default to zero and are added into a unit's base stats at battle initialization.
/// </summary>
public sealed class General : Entity
{
    private readonly List<Skill> _skills = [];
    private readonly Dictionary<string, int> _skillLevels = new(StringComparer.Ordinal);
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

        if (mental < 1 || mental > RuleLimits.MaxStat)
        {
            throw new ArgumentOutOfRangeException(nameof(mental), mental, $"General mental must be from 1 through {RuleLimits.MaxStat}.");
        }

        if (level < 1 || level > RuleLimits.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"General level must be from 1 through {RuleLimits.MaxLevel}.");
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
    public int Level { get; private set; }

    /// <summary>Experience this general has earned. It also counts toward the user's level.</summary>
    public int Experience { get; private set; }

    /// <summary>
    /// Raises the general one level. A village trains its generals this way.
    /// A general already at <see cref="RuleLimits.MaxLevel"/> cannot rise.
    /// </summary>
    public void RaiseLevel()
    {
        if (Level >= RuleLimits.MaxLevel)
        {
            throw new InvalidOperationException($"General level cannot pass {RuleLimits.MaxLevel}.");
        }

        Level++;
    }

    /// <summary>Adds experience this general earned. The amount cannot be negative.</summary>
    public void AddExperience(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Experience cannot be negative.");
        }

        Experience = RuleLimits.SaturatingAdd(Experience, amount);
    }

    /// <summary>Spends experience this general has already earned. The amount cannot pass what they hold.</summary>
    public void SpendExperience(int amount)
    {
        if (amount < 0 || amount > Experience)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Experience spend must be from 0 through the experience held.");
        }

        Experience -= amount;
    }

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
        _skillLevels[skill.Id] = 1;
    }

    /// <summary>True when this general has learned <paramref name="skillId"/>.</summary>
    public bool Knows(string skillId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skillId);
        return _skillLevels.ContainsKey(skillId);
    }

    /// <summary>Level of a known skill. Zero when the general has not learned it.</summary>
    public int SkillLevelOf(string skillId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skillId);
        return _skillLevels.TryGetValue(skillId, out int level) ? level : 0;
    }

    /// <summary>Raises a known skill by one level. The village decides whether the cap allows it.</summary>
    public void RaiseSkillLevel(string skillId)
    {
        if (!Knows(skillId))
        {
            throw new InvalidOperationException($"The general does not know '{skillId}'.");
        }

        _skillLevels[skillId]++;
    }
}
