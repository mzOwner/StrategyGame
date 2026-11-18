using Strategy.Core.Effects;
using Strategy.Core.Items;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Content;

internal static class UnitLoader
{
    public static Dictionary<string, UnitTypeData> Load(
        string dataDirectory,
        Dictionary<string, Skill> skills,
        Dictionary<string, Item> items)
    {
        var units = new Dictionary<string, UnitTypeData>(StringComparer.Ordinal);
        foreach ((string path, UnitRecord record) in JsonFiles.ReadAll<UnitRecord>(Path.Combine(dataDirectory, "Units")))
        {
            UnitTypeData unit = ToUnit(record, path, skills, items);
            ContentIndex.Add(units, unit.Id, unit, path);
        }

        return units;
    }

    private static UnitTypeData ToUnit(
        UnitRecord record,
        string path,
        Dictionary<string, Skill> skills,
        Dictionary<string, Item> items)
    {
        string id = ContentIndex.RequireText(record.Id, "id", path);
        string name = ContentIndex.RequireText(record.Name, "name", path);
        try
        {
            if (record.Mental != 0)
            {
                throw new InvalidDataException($"Unit mental must be zero in '{path}'.");
            }

            _ = new UnitStats(
                record.MaxHealth,
                record.Attack,
                record.Defense,
                record.Movement,
                record.Range,
                record.Accuracy,
                record.Evasion,
                record.Critical,
                record.Mental);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidDataException($"Invalid unit stats in '{path}'.", exception);
        }

        var loadout = new List<Skill>(record.Skills.Count);
        foreach (string skillId in record.Skills)
        {
            if (!skills.TryGetValue(skillId, out Skill? skill))
            {
                throw new InvalidDataException($"Unit '{id}' references unknown skill '{skillId}' in '{path}'.");
            }

            loadout.Add(skill);
        }

        try
        {
            SkillLoadout.RequireUnit(loadout, id);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"{exception.Message} Unit file '{path}'.", exception);
        }

        foreach (string itemId in record.Items)
        {
            if (!items.ContainsKey(itemId))
            {
                throw new InvalidDataException($"Unit '{id}' references unknown item '{itemId}' in '{path}'.");
            }
        }

        var effects = new List<EffectDefinition>(record.Effects.Count);
        foreach (EffectRecord effect in record.Effects)
        {
            effects.Add(EffectReader.ToEffect(effect, path));
        }

        return new UnitTypeData
        {
            Id = id,
            Name = name,
            MaxHealth = record.MaxHealth,
            Attack = record.Attack,
            Defense = record.Defense,
            Movement = record.Movement,
            Range = record.Range,
            Accuracy = record.Accuracy,
            Evasion = record.Evasion,
            Critical = record.Critical,
            Mental = record.Mental,
            SkillIds = record.Skills,
            ItemIds = record.Items,
            Effects = effects
        };
    }
}

internal sealed class UnitTypeData
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public int MaxHealth { get; init; }

    public int Attack { get; init; }

    public int Defense { get; init; }

    public int Movement { get; init; }

    public int Range { get; init; }

    public int Accuracy { get; init; }

    public int Evasion { get; init; }

    public int Critical { get; init; }

    public int Mental { get; init; }

    public required IReadOnlyList<string> SkillIds { get; init; }

    public required IReadOnlyList<string> ItemIds { get; init; }

    public required IReadOnlyList<EffectDefinition> Effects { get; init; }
}
