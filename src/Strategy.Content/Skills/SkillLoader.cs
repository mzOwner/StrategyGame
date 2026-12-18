using Strategy.Content.Catalog;
using Strategy.Content.Effects;
using Strategy.Content.Json;
using Strategy.Core.Actions;
using Strategy.Core.Effects;
using Strategy.Core.Skills;
using Strategy.Core.Stats;

namespace Strategy.Content.Skills;

internal static class SkillLoader
{
    public static Dictionary<string, Skill> Load(string dataDirectory)
    {
        var skills = new Dictionary<string, Skill>(StringComparer.Ordinal);
        foreach ((string path, SkillRecord record) in JsonFiles.ReadAll<SkillRecord>(Path.Combine(dataDirectory, "Skills")))
        {
            Skill skill = ToSkill(record, path);
            ContentIndex.Add(skills, skill.Id, skill, path);
        }

        return skills;
    }

    private static Skill ToSkill(SkillRecord record, string path)
    {
        if (record.Target is null)
        {
            throw new InvalidDataException($"Skill target is missing in '{path}'.");
        }

        EffectDefinition? effect = record.Effect is null ? null : EffectReader.ToEffect(record.Effect, path);
        var bonuses = new List<StatModifier>(record.Bonuses.Count);
        foreach (SkillBonusRecord bonus in record.Bonuses)
        {
            if (bonus.Stat is null)
            {
                throw new InvalidDataException($"Skill bonus stat is missing in '{path}'.");
            }

            bonuses.Add(new StatModifier(bonus.Stat.Value, bonus.Amount));
        }
        var grants = new List<ActionGrantSpec>(record.Grants.Count);
        foreach (SkillGrantRecord grant in record.Grants)
        {
            if (grant.Action is null)
            {
                throw new InvalidDataException($"Skill grant action is missing in '{path}'.");
            }

            if (grant.Count < 1)
            {
                throw new InvalidDataException($"Skill grant count must be at least 1 in '{path}'.");
            }

            grants.Add(new ActionGrantSpec(
                grant.Action.Value,
                grant.Count,
                grant.SurvivesNormalCompletion,
                grant.Expiration ?? ActionExpiration.CurrentOwnerTurnEnd,
                new ActionRestriction { RequiresActiveOwner = grant.RequiresActiveOwner }));
        }

        try
        {
            return new Skill(
                ContentIndex.RequireText(record.Id, "id", path),
                ContentIndex.RequireText(record.Name, "name", path),
                record.Target.Value,
                record.Power,
                record.Range,
                record.CooldownTurns,
                effect,
                new SkillCost(record.MovementActionCost, record.AttackActionCost, record.ResourceCost),
                grants,
                record.RequiresOpenActivation,
                record.PreventsCounterattack,
                record.PreventsPassage,
                record.Kind,
                record.AttackPercent,
                bonuses);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"Invalid skill in '{path}'.", exception);
        }
    }
}
