using Strategy.Core.Rules;

namespace Strategy.Core.Villages;

/// <summary>
/// A structure the village can raise. Each structure has one job.
/// Barracks, the stable, archery, and the siege workshop recruit.
/// The farm and the mine produce. The command hall handles generals. The gate is the village hit points.
/// The headquarters caps every other building.
/// Each level has its own food price. A structure with one price pays that price at every level.
/// </summary>
public sealed class StructureDefinition
{
    private StructureDefinition(
        string id,
        string name,
        StructureRole role,
        string? goodId,
        int yieldPerLevel,
        string? unitTypeId,
        int roomPerLevel,
        int generalsPerLevel,
        int defensePerLevel,
        int populationPerLevel,
        int maxLevel,
        IReadOnlyList<GoodCost> cost,
        IReadOnlyList<int>? foodByLevel,
        IReadOnlyList<int>? yieldByLevel,
        IReadOnlyList<int>? hitPointsByLevel = null,
        IReadOnlyList<int>? populationByLevel = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "Structure role is not defined.");
        }

        if (maxLevel < 1 || maxLevel > VillageLimits.MaxBuildingLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, $"Structure level must be from 1 through {VillageLimits.MaxBuildingLevel}.");
        }

        Id = id;
        Name = name;
        Role = role;
        GoodId = goodId;
        YieldPerLevel = yieldPerLevel;
        UnitTypeId = unitTypeId;
        RoomPerLevel = roomPerLevel;
        GeneralsPerLevel = generalsPerLevel;
        DefensePerLevel = defensePerLevel;
        PopulationPerLevel = populationPerLevel;
        MaxLevel = maxLevel;
        Cost = Copy(cost);
        FoodByLevel = CopyLevels(foodByLevel, maxLevel, VillageLimits.MaxPile, "Structure food");
        YieldByLevel = CopyLevels(yieldByLevel, maxLevel, VillageLimits.MaxYield, "Structure yield");
        HitPointsByLevel = CopyLevels(hitPointsByLevel, maxLevel, RuleLimits.MaxHealth, "Gate hit points");
        PopulationByLevel = CopyLevels(populationByLevel, maxLevel, VillageLimits.MaxPopulation, "Headquarters population");
        if (FoodByLevel is not null && FoodByLevel[0] != Cost[0].Amount)
        {
            throw new ArgumentException("Level 1 food must match the structure cost.");
        }
    }

    /// <summary>A structure that adds <paramref name="goodId"/> each day, once for each level.</summary>
    public static StructureDefinition Produce(
        string id,
        string name,
        string goodId,
        int yieldPerLevel,
        int maxLevel,
        IReadOnlyList<GoodCost> cost,
        IReadOnlyList<int>? foodByLevel = null,
        IReadOnlyList<int>? yieldByLevel = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(goodId);
        RequireAmount(yieldPerLevel, VillageLimits.MaxYield, nameof(yieldPerLevel), "Structure yield");
        return new StructureDefinition(id, name, StructureRole.Produce, goodId, yieldPerLevel, null, 0, 0, 0, 0, maxLevel, cost, foodByLevel, yieldByLevel);
    }

    /// <summary>
    /// A structure that recruits the unit class <paramref name="unitTypeId"/>.
    /// Each level makes room for <paramref name="roomPerLevel"/> units of that class, at home or away.
    /// </summary>
    public static StructureDefinition Recruit(
        string id,
        string name,
        string unitTypeId,
        int roomPerLevel,
        int maxLevel,
        IReadOnlyList<GoodCost> cost,
        IReadOnlyList<int>? foodByLevel = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        RequireAmount(roomPerLevel, VillageLimits.MaxCap, nameof(roomPerLevel), "Structure room");
        return new StructureDefinition(id, name, StructureRole.Recruit, null, 0, unitTypeId, roomPerLevel, 0, 0, 0, maxLevel, cost, foodByLevel, null);
    }

    /// <summary>
    /// The headquarters. Its level is the cap for every other building and for population.
    /// Each level after the opening level spends two construction points.
    /// <paramref name="populationByLevel"/> is the population cap at each level.
    /// Without that list, each level adds <paramref name="populationPerLevel"/>.
    /// </summary>
    public static StructureDefinition Headquarters(
        string id,
        string name,
        int populationPerLevel,
        int maxLevel,
        IReadOnlyList<GoodCost> cost,
        IReadOnlyList<int>? foodByLevel = null,
        IReadOnlyList<int>? populationByLevel = null)
    {
        if (populationByLevel is null)
        {
            RequireAmount(populationPerLevel, VillageLimits.MaxCap, nameof(populationPerLevel), "Headquarters population");
        }

        return new StructureDefinition(
            id,
            name,
            StructureRole.Headquarters,
            null,
            0,
            null,
            0,
            0,
            0,
            populationPerLevel,
            maxLevel,
            cost,
            foodByLevel,
            null,
            null,
            populationByLevel);
    }

    /// <summary>The command hall. Each level makes room for <paramref name="generalsPerLevel"/> generals.</summary>
    public static StructureDefinition CommandHall(
        string id,
        string name,
        int generalsPerLevel,
        int maxLevel,
        IReadOnlyList<GoodCost> cost,
        IReadOnlyList<int>? foodByLevel = null)
    {
        RequireAmount(generalsPerLevel, VillageLimits.MaxCap, nameof(generalsPerLevel), "Command hall room");
        return new StructureDefinition(id, name, StructureRole.CommandHall, null, 0, null, 0, generalsPerLevel, 0, 0, maxLevel, cost, foodByLevel, null);
    }

    /// <summary>
    /// The gate. Its hit points are the village hit points.
    /// <paramref name="hitPointsByLevel"/> is the hit points at each level.
    /// Without that list, each level adds <paramref name="hitPointsPerLevel"/>.
    /// </summary>
    public static StructureDefinition Gate(
        string id,
        string name,
        int hitPointsPerLevel,
        int maxLevel,
        IReadOnlyList<GoodCost> cost,
        IReadOnlyList<int>? foodByLevel = null,
        IReadOnlyList<int>? hitPointsByLevel = null)
    {
        if (hitPointsByLevel is null)
        {
            RequireAmount(hitPointsPerLevel, VillageLimits.MaxDefense, nameof(hitPointsPerLevel), "Gate hit points");
        }

        return new StructureDefinition(id, name, StructureRole.Gate, null, 0, null, 0, 0, hitPointsPerLevel, 0, maxLevel, cost, foodByLevel, null, hitPointsByLevel);
    }

    /// <summary>Content id.</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>The job this structure performs.</summary>
    public StructureRole Role { get; }

    /// <summary>
    /// Construction points one paid level spends.
    /// Every building spends one. Each headquarters level after the opening level spends two.
    /// </summary>
    public int ConstructionPoints => Role == StructureRole.Headquarters ? 2 : 1;

    /// <summary>Stock produced each day, once for each level. Set only for <see cref="StructureRole.Produce"/>.</summary>
    public string? GoodId { get; }

    /// <summary>Amount of <see cref="GoodId"/> one level adds when this structure has no yield list.</summary>
    public int YieldPerLevel { get; }

    /// <summary>Unit class id recruited here, such as "infantry". Set only for <see cref="StructureRole.Recruit"/>.</summary>
    public string? UnitTypeId { get; }

    /// <summary>Units of <see cref="UnitTypeId"/> the village can keep per level. Every type in the class shares this room.</summary>
    public int RoomPerLevel { get; }

    /// <summary>Generals the village can keep per command hall level.</summary>
    public int GeneralsPerLevel { get; }

    /// <summary>Hit points added per gate level when this gate has no hit point list.</summary>
    public int DefensePerLevel { get; }

    /// <summary>Village hit points at each gate level. Null multiplies <see cref="DefensePerLevel"/> by the level.</summary>
    public IReadOnlyList<int>? HitPointsByLevel { get; }

    /// <summary>Population one headquarters level adds when this headquarters has no population list. Zero on every other structure.</summary>
    public int PopulationPerLevel { get; }

    /// <summary>Population cap at each headquarters level. Null multiplies <see cref="PopulationPerLevel"/> by the level.</summary>
    public IReadOnlyList<int>? PopulationByLevel { get; }

    /// <summary>
    /// Highest level this structure can reach. Content that omits it uses <see cref="VillageLimits.MaxBuildingLevel"/>.
    /// Play is also stopped by the user level, the headquarters, and construction points.
    /// </summary>
    public int MaxLevel { get; }

    /// <summary>Level-1 price. <see cref="FoodAt"/> is the food paid to reach each level.</summary>
    public IReadOnlyList<GoodCost> Cost { get; }

    /// <summary>Food paid to reach each level, from level 1. Null pays <see cref="Cost"/> at every level.</summary>
    public IReadOnlyList<int>? FoodByLevel { get; }

    /// <summary>Food or diamond produced for one day at each level. Null multiplies <see cref="YieldPerLevel"/> by the level.</summary>
    public IReadOnlyList<int>? YieldByLevel { get; }

    /// <summary>Food paid to reach <paramref name="level"/>.</summary>
    public int FoodAt(int level)
    {
        return AmountAt(FoodByLevel, level, Cost[0].Amount);
    }

    /// <summary>Amount this structure adds on one day while it stands at <paramref name="level"/>.</summary>
    public int YieldAt(int level)
    {
        if (YieldByLevel is not null)
        {
            return AmountAt(YieldByLevel, level, YieldByLevel[0]);
        }

        if (level < 1 || level > MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be from 1 through {MaxLevel}.");
        }

        return RuleLimits.SaturatingMultiply(YieldPerLevel, level);
    }

    /// <summary>Village hit points while the gate stands at <paramref name="level"/>.</summary>
    public int HitPointsAt(int level)
    {
        if (HitPointsByLevel is not null)
        {
            return AmountAt(HitPointsByLevel, level, HitPointsByLevel[0]);
        }

        if (level < 1 || level > MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be from 1 through {MaxLevel}.");
        }

        return RuleLimits.SaturatingMultiply(DefensePerLevel, level);
    }

    /// <summary>Population the headquarters can hold while it stands at <paramref name="level"/>.</summary>
    public int PopulationAt(int level)
    {
        if (PopulationByLevel is not null)
        {
            return AmountAt(PopulationByLevel, level, PopulationByLevel[0]);
        }

        if (level < 1 || level > MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be from 1 through {MaxLevel}.");
        }

        return RuleLimits.SaturatingMultiply(PopulationPerLevel, level);
    }

    private static void RequireAmount(int value, int max, string name, string label)
    {
        if (value < 1 || value > max)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{label} must be from 1 through {max}.");
        }
    }

    private static GoodCost[] Copy(IReadOnlyList<GoodCost> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Count == 0)
        {
            throw new ArgumentException("A structure needs a cost.", nameof(source));
        }

        var copy = new GoodCost[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            copy[i] = source[i] ?? throw new ArgumentException("A structure cost is missing.", nameof(source));
        }

        return copy;
    }

    private static int[]? CopyLevels(IReadOnlyList<int>? source, int maxLevel, int maxAmount, string label)
    {
        if (source is null)
        {
            return null;
        }

        if (source.Count != maxLevel)
        {
            throw new ArgumentException($"{label} needs one amount for each of the {maxLevel} levels.");
        }

        var copy = new int[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            if (source[i] < 1 || source[i] > maxAmount)
            {
                throw new ArgumentOutOfRangeException(nameof(source), source[i], $"{label} must be from 1 through {maxAmount}.");
            }

            copy[i] = source[i];
        }

        return copy;
    }

    private int AmountAt(IReadOnlyList<int>? amounts, int level, int flat)
    {
        if (level < 1 || level > MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be from 1 through {MaxLevel}.");
        }

        return amounts is null ? flat : amounts[level - 1];
    }
}
