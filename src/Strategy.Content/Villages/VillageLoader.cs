using Strategy.Content.Catalog;
using Strategy.Content.Json;
using Strategy.Content.Units;
using Strategy.Core.Items;
using Strategy.Core.Units;
using Strategy.Core.Villages;

namespace Strategy.Content.Villages;

internal static class VillageLoader
{
    public static VillageRules Load(
        string dataDirectory,
        Dictionary<string, UnitTypeData> units,
        Dictionary<string, Item> items)
    {
        string directory = Path.Combine(dataDirectory, "Village");
        List<(string Path, VillageRecord Value)> files = JsonFiles.ReadAll<VillageRecord>(directory);
        if (files.Count != 1)
        {
            throw new InvalidDataException($"The village folder must contain one rules file. Found {files.Count} in '{directory}'.");
        }

        (string path, VillageRecord record) = files[0];
        VillageRules rules = ToRules(record, path, units);

        foreach (MarketItem offer in rules.MarketItems)
        {
            if (!items.ContainsKey(offer.ItemId))
            {
                throw new InvalidDataException($"Village market item '{offer.ItemId}' is not an item in '{path}'.");
            }
        }

        return rules;
    }

    private static VillageRules ToRules(VillageRecord record, string path, Dictionary<string, UnitTypeData> units)
    {
        if (record.Stocks is null || record.Stocks.Count == 0)
        {
            throw new InvalidDataException($"Missing stocks in '{path}'.");
        }

        if (record.Structures is null)
        {
            throw new InvalidDataException($"Missing structures in '{path}'.");
        }

        if (record.Recruits is null)
        {
            throw new InvalidDataException($"Missing recruits in '{path}'.");
        }

        if (record.Generals is null)
        {
            throw new InvalidDataException($"Missing generals in '{path}'.");
        }

        if (record.Market is null || record.Market.Stocks is null || record.Market.Items is null)
        {
            throw new InvalidDataException($"Missing market in '{path}'.");
        }

        try
        {
            var stocks = new List<StockDefinition>(record.Stocks.Count);
            foreach (StockRecord stock in record.Stocks)
            {
                if (stock.Kind is null)
                {
                    throw new InvalidDataException($"Stock kind is missing in '{path}'.");
                }

                stocks.Add(new StockDefinition(
                    ContentIndex.RequireText(stock.Id, "stock id", path),
                    ContentIndex.RequireText(stock.Name, "stock name", path),
                    stock.Kind.Value));
            }

            var structures = new List<StructureDefinition>(record.Structures.Count);
            foreach (StructureRecord structure in record.Structures)
            {
                if (structure.Role is null)
                {
                    throw new InvalidDataException($"Structure role is missing in '{path}'.");
                }

                string id = ContentIndex.RequireText(structure.Id, "structure id", path);
                string name = ContentIndex.RequireText(structure.Name, "structure name", path);
                int maxLevel = structure.MaxLevel == 0 ? VillageLimits.MaxBuildingLevel : structure.MaxLevel;
                int[]? foodByLevel = structure.Costs;
                GoodCost[] cost = foodByLevel is { Length: > 0 }
                    ? [new GoodCost(ContentIndex.RequireText(record.Food, "food", path), foodByLevel[0])]
                    : Costs(structure.Cost, $"structure '{id}'", path, required: true);
                int yield = structure.Yields is { Length: > 0 } ? structure.Yields[0] : structure.Yield;
                structures.Add(structure.Role.Value switch
                {
                    StructureRole.Produce => StructureDefinition.Produce(id, name, ContentIndex.RequireText(structure.Good ?? string.Empty, "structure good", path), yield, maxLevel, cost, foodByLevel, structure.Yields),
                    StructureRole.Recruit => StructureDefinition.Recruit(id, name, ContentIndex.RequireText(structure.Unit ?? string.Empty, "structure unit", path), structure.Room, maxLevel, cost, foodByLevel),
                    StructureRole.Headquarters => StructureDefinition.Headquarters(
                        id,
                        name,
                        structure.PopulationLevels is { Length: > 0 } ? structure.PopulationLevels[0] : structure.Population,
                        maxLevel,
                        cost,
                        foodByLevel,
                        structure.PopulationLevels),
                    StructureRole.CommandHall => StructureDefinition.CommandHall(id, name, structure.Generals, maxLevel, cost, foodByLevel),
                    StructureRole.Gate => StructureDefinition.Gate(
                        id,
                        name,
                        structure.HitPoints is { Length: > 0 } ? structure.HitPoints[0] : structure.Defense,
                        maxLevel,
                        cost,
                        foodByLevel,
                        structure.HitPoints),
                    _ => throw new InvalidDataException($"Structure role is not defined in '{path}'.")
                });
            }

            var recruits = new List<RecruitOffer>(record.Recruits.Count);
            foreach (RecruitRecord recruit in record.Recruits)
            {
                string unitId = ContentIndex.RequireText(recruit.Unit, "recruit unit", path);
                if (!units.TryGetValue(unitId, out UnitTypeData? unit))
                {
                    throw new InvalidDataException($"Village recruit '{unitId}' is not a unit in '{path}'.");
                }

                if (recruit.Level < 1 || recruit.Level > VillageLimits.MaxBuildingLevel)
                {
                    throw new InvalidDataException(
                        $"Village recruit '{unitId}' level must be from 1 through {VillageLimits.MaxBuildingLevel} in '{path}'.");
                }

                if (!Enum.IsDefined((UnitRank)recruit.Rank))
                {
                    throw new InvalidDataException($"Village recruit '{unitId}' rank must be from 1 through 7 in '{path}'.");
                }

                if (recruit.Population < 1 || recruit.Population > VillageLimits.MaxCap)
                {
                    throw new InvalidDataException(
                        $"Village recruit '{unitId}' population must be from 1 through {VillageLimits.MaxCap} in '{path}'.");
                }

                recruits.Add(new RecruitOffer(
                    unitId,
                    recruit.Population,
                    UnitClassIds.Of(unit.Class),
                    recruit.Level,
                    (UnitRank)recruit.Rank));
            }

            var generals = new List<GeneralOffer>(record.Generals.Count);
            foreach (GeneralRecord general in record.Generals)
            {
                int level = general.Level == 0 ? 1 : general.Level;
                generals.Add(new GeneralOffer(
                    ContentIndex.RequireText(general.Id, "general id", path),
                    ContentIndex.RequireText(general.Name, "general name", path),
                    general.Mental,
                    Costs(general.Cost, $"general '{general.Id}'", path, required: true),
                    level,
                    new GeneralAttributes(
                        general.Health,
                        general.Damage,
                        general.Defense,
                        general.Accuracy,
                        general.Evasion,
                        general.Movement,
                        general.Critical)));
            }

            var marketStocks = new List<MarketStock>(record.Market.Stocks.Count);
            foreach (MarketStockRecord offer in record.Market.Stocks)
            {
                int amount = offer.Amount == 0 ? 1 : offer.Amount;
                marketStocks.Add(new MarketStock(
                    ContentIndex.RequireText(offer.Id, "market stock", path),
                    offer.Price,
                    amount));
            }

            var marketItems = new List<MarketItem>(record.Market.Items.Count);
            foreach (MarketItemRecord offer in record.Market.Items)
            {
                marketItems.Add(new MarketItem(
                    ContentIndex.RequireText(offer.Id, "market item", path),
                    offer.Price));
            }

            if (record.StartingLevel < 1)
            {
                throw new InvalidDataException($"Missing starting level in '{path}'.");
            }

            string foodId = ContentIndex.RequireText(record.Food, "food", path);
            GoodCost[] training = record.TrainingLevels is { Length: > 0 }
                ? [new GoodCost(foodId, record.TrainingLevels[0])]
                : Costs(record.Training, "training", path, required: true);

            return new VillageRules(
                ContentIndex.RequireText(record.Diamond, "diamond", path),
                foodId,
                stocks,
                Costs(record.Starting, "starting stock", path, required: false),
                structures,
                record.StartingStructures ?? throw new InvalidDataException($"Missing starting structures in '{path}'."),
                string.IsNullOrWhiteSpace(record.StartingGeneral) ? null : record.StartingGeneral,
                recruits,
                generals,
                training,
                marketStocks,
                marketItems,
                record.StartingLevel,
                record.ExperiencePerLevel,
                record.TrainingLevels,
                record.SkillDiamond);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException)
        {
            throw new InvalidDataException($"Invalid village rules in '{path}'.", exception);
        }
    }

    private static GoodCost[] Costs(Dictionary<string, int>? costs, string field, string path, bool required)
    {
        if (costs is null || (required && costs.Count == 0))
        {
            throw new InvalidDataException($"Missing {field} in '{path}'.");
        }

        var list = new GoodCost[costs.Count];
        int index = 0;
        foreach ((string id, int amount) in costs)
        {
            list[index++] = new GoodCost(id, amount);
        }

        return list;
    }
}

internal sealed class VillageRecord
{
    public string Diamond { get; init; } = string.Empty;

    public string Food { get; init; } = string.Empty;

    public List<StockRecord>? Stocks { get; init; }

    public Dictionary<string, int>? Starting { get; init; }

    public List<StructureRecord>? Structures { get; init; }

    public List<string>? StartingStructures { get; init; }

    public int StartingLevel { get; init; }

    public int ExperiencePerLevel { get; init; }

    public int SkillDiamond { get; init; }

    public string? StartingGeneral { get; init; }

    public List<RecruitRecord>? Recruits { get; init; }

    public List<GeneralRecord>? Generals { get; init; }

    public Dictionary<string, int>? Training { get; init; }

    public int[]? TrainingLevels { get; init; }

    public MarketRecord? Market { get; init; }
}

internal sealed class StockRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public StockKind? Kind { get; init; }
}

internal sealed class StructureRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public StructureRole? Role { get; init; }

    public string? Good { get; init; }

    public int Yield { get; init; }

    public string? Unit { get; init; }

    public int Room { get; init; }

    public int Generals { get; init; }

    public int Population { get; init; }

    public int[]? PopulationLevels { get; init; }

    public int Defense { get; init; }

    public int[]? HitPoints { get; init; }

    public int MaxLevel { get; init; }

    public int[]? Costs { get; init; }

    public int[]? Yields { get; init; }

    public Dictionary<string, int>? Cost { get; init; }
}

internal sealed class RecruitRecord
{
    public string Unit { get; init; } = string.Empty;

    public int Level { get; init; }

    public int Rank { get; init; }

    public int Population { get; init; }
}

internal sealed class GeneralRecord
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public int Mental { get; init; }

    public int Level { get; init; }

    public int Health { get; init; }

    public int Damage { get; init; }

    public int Defense { get; init; }

    public int Accuracy { get; init; }

    public int Evasion { get; init; }

    public int Movement { get; init; }

    public int Critical { get; init; }

    public Dictionary<string, int>? Cost { get; init; }
}

internal sealed class MarketRecord
{
    public List<MarketStockRecord>? Stocks { get; init; }

    public List<MarketItemRecord>? Items { get; init; }
}

internal sealed class MarketStockRecord
{
    public string Id { get; init; } = string.Empty;

    public int Price { get; init; }

    public int Amount { get; init; }
}

internal sealed class MarketItemRecord
{
    public string Id { get; init; } = string.Empty;

    public int Price { get; init; }
}
