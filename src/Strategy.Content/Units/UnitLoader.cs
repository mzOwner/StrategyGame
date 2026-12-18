using Strategy.Content.Catalog;
using Strategy.Content.Effects;
using Strategy.Content.Json;
using Strategy.Core.Effects;
using Strategy.Core.Items;
using Strategy.Core.Rules;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Content.Units;

internal static class UnitLoader
{
    public static Dictionary<string, UnitTypeData> Load(
        string dataDirectory,
        Dictionary<string, Skill> skills,
        Dictionary<string, Item> items)
    {
        Dictionary<UnitClass, UnitRecord> classes = LoadClasses(dataDirectory);
        var units = new Dictionary<string, UnitTypeData>(StringComparer.Ordinal);
        foreach ((string path, UnitRecord record) in JsonFiles.ReadAll<UnitRecord>(Path.Combine(dataDirectory, "Units")))
        {
            UnitTypeData unit = ToUnit(record, path, classes, skills, items);
            ContentIndex.Add(units, unit.Id, unit, path);
        }

        return units;
    }

    private static Dictionary<UnitClass, UnitRecord> LoadClasses(string dataDirectory)
    {
        var classes = new Dictionary<UnitClass, UnitRecord>();
        foreach ((string path, UnitRecord record) in JsonFiles.ReadAll<UnitRecord>(Path.Combine(dataDirectory, "UnitClasses")))
        {
            UnitClass unitClass = RequireClass(record, path);
            string id = ContentIndex.RequireText(record.Id, "id", path);
            if (!string.Equals(id, UnitClassIds.Of(unitClass), StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Unit class '{unitClass}' must use id '{UnitClassIds.Of(unitClass)}' in '{path}'.");
            }

            if (!classes.TryAdd(unitClass, record))
            {
                throw new InvalidDataException($"Unit class '{unitClass}' is defined twice in '{path}'.");
            }
        }

        foreach (UnitClass unitClass in Enum.GetValues<UnitClass>())
        {
            if (!classes.ContainsKey(unitClass))
            {
                throw new InvalidDataException($"Unit class '{unitClass}' has no baseline.");
            }
        }

        return classes;
    }

    private static UnitTypeData ToUnit(
        UnitRecord record,
        string path,
        Dictionary<UnitClass, UnitRecord> classes,
        Dictionary<string, Skill> skills,
        Dictionary<string, Item> items)
    {
        string id = ContentIndex.RequireText(record.Id, "id", path);
        string name = ContentIndex.RequireText(record.Name, "name", path);
        UnitClass unitClass = RequireClass(record, path);
        UnitRecord baseline = classes[unitClass];
        string baselinePath = UnitClassIds.Of(unitClass);
        int maxHealth = RequireStat(record.MaxHealth, "maxHealth", path);
        int attack = RequireStat(record.Attack, "attack", path);
        int defense = RequireStat(record.Defense, "defense", path);
        int movement = RequireStat(record.Movement, "movement", path);
        int accuracy = RequireStat(record.Accuracy, "accuracy", path);
        int evasion = RequireStat(record.Evasion, "evasion", path);
        int critical = RequireStat(record.Critical, "critical", path);
        int minimumRange = RequireStat(record.MinimumRange, "minimumRange", path);
        int maximumRange = RequireStat(record.MaximumRange, "maximumRange", path);
        UnitGrowthCoefficients growth = RequireGrowth(record.Growth, path);
        if (record.Mental != 0)
        {
            throw new InvalidDataException($"Unit mental must be zero in '{path}'.");
        }

        if (minimumRange < 1 || maximumRange < minimumRange || maximumRange > RuleLimits.MaxRange)
        {
            throw new InvalidDataException($"Unit range must run from 1 through {RuleLimits.MaxRange} in '{path}'.");
        }

        try
        {
            growth.Validate();
            _ = new UnitStats(
                maxHealth,
                attack,
                defense,
                movement,
                maximumRange,
                accuracy,
                evasion,
                critical,
                record.Mental,
                minimumRange);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidDataException($"Invalid unit stats in '{path}'.", exception);
        }

        var loadout = new List<Skill>(baseline.Skills.Count);
        foreach (string skillId in baseline.Skills)
        {
            if (!skills.TryGetValue(skillId, out Skill? skill))
            {
                throw new InvalidDataException($"Unit '{id}' references unknown skill '{skillId}' in '{baselinePath}'.");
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

        foreach (string itemId in baseline.Items)
        {
            if (!items.ContainsKey(itemId))
            {
                throw new InvalidDataException($"Unit '{id}' references unknown item '{itemId}' in '{baselinePath}'.");
            }
        }

        var effects = new List<EffectDefinition>(baseline.Effects.Count + record.Effects.Count);
        foreach (EffectRecord effect in baseline.Effects)
        {
            effects.Add(EffectReader.ToEffect(effect, baselinePath));
        }

        foreach (EffectRecord effect in record.Effects)
        {
            effects.Add(EffectReader.ToEffect(effect, path));
        }

        var effectIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (EffectDefinition effect in effects)
        {
            if (!effectIds.Add(effect.Id))
            {
                throw new InvalidDataException($"Unit '{id}' repeats effect '{effect.Id}' in '{path}'.");
            }
        }

        return new UnitTypeData
        {
            Id = id,
            Name = name,
            Class = unitClass,
            MaxHealth = maxHealth,
            Attack = attack,
            Defense = defense,
            Movement = movement,
            MinimumRange = minimumRange,
            Range = maximumRange,
            Accuracy = accuracy,
            Evasion = evasion,
            Critical = critical,
            Mental = record.Mental,
            Growth = growth,
            SkillIds = baseline.Skills,
            ItemIds = baseline.Items,
            Effects = effects
        };
    }

    private static UnitClass RequireClass(UnitRecord record, string path)
    {
        if (record.Class is not UnitClass unitClass || !Enum.IsDefined(unitClass))
        {
            throw new InvalidDataException($"Unit class is missing in '{path}'.");
        }

        return unitClass;
    }

    private static int RequireStat(int? value, string field, string path)
    {
        if (value is not int stat)
        {
            throw new InvalidDataException($"Unit {field} is missing in '{path}'.");
        }

        return stat;
    }

    private static UnitGrowthCoefficients RequireGrowth(GrowthRecord? growth, string path)
    {
        if (growth is null)
        {
            throw new InvalidDataException($"Unit growth is missing in '{path}'.");
        }

        return new UnitGrowthCoefficients(
            RequireCoefficient(growth.Health, "health", path),
            RequireCoefficient(growth.Attack, "attack", path),
            RequireCoefficient(growth.Defense, "defense", path),
            RequireCoefficient(growth.Accuracy, "accuracy", path),
            RequireCoefficient(growth.Evasion, "evasion", path),
            RequireCoefficient(growth.Critical, "critical", path));
    }

    private static decimal RequireCoefficient(decimal? value, string field, string path)
    {
        if (value is not decimal coefficient)
        {
            throw new InvalidDataException($"Unit growth {field} is missing in '{path}'.");
        }

        return coefficient;
    }
}

internal sealed class UnitTypeData
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public UnitClass Class { get; init; }

    public int MaxHealth { get; init; }

    public int Attack { get; init; }

    public int Defense { get; init; }

    public int Movement { get; init; }

    public int MinimumRange { get; init; }

    public int Range { get; init; }

    public int Accuracy { get; init; }

    public int Evasion { get; init; }

    public int Critical { get; init; }

    public int Mental { get; init; }

    public UnitGrowthCoefficients Growth { get; init; }

    public required IReadOnlyList<string> SkillIds { get; init; }

    public required IReadOnlyList<string> ItemIds { get; init; }

    public required IReadOnlyList<EffectDefinition> Effects { get; init; }
}
