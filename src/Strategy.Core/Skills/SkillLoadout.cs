namespace Strategy.Core.Skills;

/// <summary>Required skill counts for a unit and for a general.</summary>
public static class SkillLoadout
{
    /// <summary>Active skills on a unit.</summary>
    public const int UnitActiveSkills = 1;

    /// <summary>Passive skills on a unit.</summary>
    public const int UnitPassiveSkills = 2;

    /// <summary>Active skills on a general.</summary>
    public const int GeneralActiveSkills = 1;

    /// <summary>Passive skills on a general.</summary>
    public const int GeneralPassiveSkills = 5;

    /// <summary>Throws when <paramref name="skills"/> is not one active skill and two passive skills.</summary>
    public static void RequireUnit(IReadOnlyList<Skill> skills, string owner)
    {
        Require(skills, UnitActiveSkills, UnitPassiveSkills, owner);
    }

    /// <summary>Throws when <paramref name="skills"/> is not one active skill and five passive skills.</summary>
    public static void RequireGeneral(IReadOnlyList<Skill> skills, string owner)
    {
        Require(skills, GeneralActiveSkills, GeneralPassiveSkills, owner);
    }

    private static void Require(IReadOnlyList<Skill> skills, int activeSkills, int passiveSkills, string owner)
    {
        ArgumentNullException.ThrowIfNull(skills);
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        int active = 0;
        int passive = 0;
        foreach (Skill skill in skills)
        {
            ArgumentNullException.ThrowIfNull(skill);
            if (skill.Kind == SkillKind.Active)
            {
                active++;
            }
            else if (skill.Kind == SkillKind.Passive)
            {
                passive++;
            }
        }

        if (skills.Count != active + passive || active != activeSkills || passive != passiveSkills)
        {
            throw new InvalidDataException(
                $"{owner} needs {activeSkills} active skill and {passiveSkills} passive skills.");
        }
    }
}
