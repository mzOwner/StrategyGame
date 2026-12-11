using Strategy.Core.Rules;

namespace Strategy.Core.Villages;

/// <summary>
/// The economy shared by every player's village. Stock, prices, and caps live here.
/// One village keeps its own stockpile, structures, roster, and generals.
/// </summary>
public sealed class VillageRules
{
    private readonly Dictionary<string, StockDefinition> _stocks;
    private readonly Dictionary<string, StructureDefinition> _structures;
    private readonly Dictionary<string, RecruitOffer> _recruits;
    private readonly Dictionary<string, GeneralOffer> _generals;
    private readonly Dictionary<string, MarketStock> _marketStocks;
    private readonly Dictionary<string, MarketItem> _marketItems;
    private readonly Dictionary<string, StructureDefinition> _recruiters;

    /// <summary>
    /// Creates the shared village rules and rejects a set that cannot run.
    /// Food pays for a building, the market, and training. A recruit's food price is not defined yet.
    /// One special stock, such as diamond, is produced by one structure and is not spent yet.
    /// The rules name one headquarters, one command hall, and one gate. Each unit class comes from one structure.
    /// No starting building stands above the headquarters.
    /// </summary>
    public VillageRules(
        string specialId,
        string foodId,
        IReadOnlyList<StockDefinition> stocks,
        IReadOnlyList<GoodCost> starting,
        IReadOnlyList<StructureDefinition> structures,
        IReadOnlyList<string> startingStructures,
        string? startingGeneralId,
        IReadOnlyList<RecruitOffer> recruits,
        IReadOnlyList<GeneralOffer> generals,
        IReadOnlyList<GoodCost> training,
        IReadOnlyList<MarketStock> marketStocks,
        IReadOnlyList<MarketItem> marketItems,
        int startingLevel,
        int experiencePerLevel,
        IReadOnlyList<int>? trainingByLevel = null,
        int skillDiamond = 5)
    {
        if (startingLevel < 1 || startingLevel > VillageLimits.MaxUserLevel)
        {
            throw new InvalidDataException($"Starting level must be from 1 through {VillageLimits.MaxUserLevel}.");
        }

        if (experiencePerLevel < 1)
        {
            throw new InvalidDataException("Experience per user level must be at least 1.");
        }

        if (skillDiamond < 1)
        {
            throw new InvalidDataException("Skill diamond must be at least 1.");
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(specialId);
        ArgumentException.ThrowIfNullOrWhiteSpace(foodId);
        if (startingGeneralId is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(startingGeneralId);
        }

        SpecialId = specialId;
        FoodId = foodId;
        StartingLevel = startingLevel;
        ExperiencePerLevel = experiencePerLevel;
        SkillDiamond = skillDiamond;
        StartingGeneralId = startingGeneralId;
        Stocks = Copy(stocks, nameof(stocks));
        Starting = Copy(starting, nameof(starting));
        Structures = Copy(structures, nameof(structures));
        StartingStructures = CopyIds(startingStructures, nameof(startingStructures));
        Recruits = Copy(recruits, nameof(recruits));
        Generals = Copy(generals, nameof(generals));
        Training = Copy(training, nameof(training));
        TrainingByLevel = CopyTraining(trainingByLevel);
        if (TrainingByLevel is not null
            && (Training.Count != 1
                || !string.Equals(Training[0].GoodId, FoodId, StringComparison.Ordinal)
                || Training[0].Amount != TrainingByLevel[0]))
        {
            throw new InvalidDataException("Level 1 training food must match the training list.");
        }
        MarketStocks = Copy(marketStocks, nameof(marketStocks));
        MarketItems = Copy(marketItems, nameof(marketItems));

        _stocks = Index(Stocks, stock => stock.Id, "stock");
        _structures = Index(Structures, structure => structure.Id, "structure");
        _recruits = Index(Recruits, offer => offer.UnitTypeId, "recruit");
        _generals = Index(Generals, offer => offer.Id, "general");
        _marketStocks = Index(MarketStocks, offer => offer.StockId, "market stock");
        _marketItems = Index(MarketItems, offer => offer.ItemId, "market item");
        Validate(
            out StructureDefinition headquarters,
            out StructureDefinition commandHall,
            out StructureDefinition gate,
            out Dictionary<string, StructureDefinition> recruiters);
        Headquarters = headquarters;
        CommandHall = commandHall;
        Gate = gate;
        _recruiters = recruiters;
    }

    /// <summary>The special stock. The mine produces it. Developing a general's skill spends it.</summary>
    public string SpecialId { get; }

    /// <summary>Diamond paid to train a skill from level 0 to level 1. Each later level costs twice the previous one.</summary>
    public int SkillDiamond { get; }

    /// <summary>Diamond paid to raise a skill to <paramref name="level"/>. Level 1 costs <see cref="SkillDiamond"/>, and each later level doubles.</summary>
    public int SkillDiamondCost(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "Skill level must be at least 1.");
        }

        if (level >= 31)
        {
            return int.MaxValue;
        }

        return RuleLimits.SaturatingMultiply(SkillDiamond, 1 << (level - 1));
    }

    /// <summary>Stock spent to buy or raise a building. It is a resource.</summary>
    public string FoodId { get; }

    /// <summary>Level a new user starts at. It grants that many construction points.</summary>
    public int StartingLevel { get; }

    /// <summary>
    /// Scale of the user experience curve. Unit experience and general experience both count.
    /// The gap from level N to N+1 is this scale times N times (N + 9), divided by 10.
    /// That gap is spent. The curve bends gradually.
    /// </summary>
    public int ExperiencePerLevel { get; }

    /// <summary>Experience required to rise from <paramref name="level"/> to the next level.</summary>
    public int ExperienceToAdvance(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "User level must be at least 1.");
        }

        long cost = (long)ExperiencePerLevel * level * (level + 9) / 10;
        if (cost < 1)
        {
            return 1;
        }

        if (cost > int.MaxValue)
        {
            return int.MaxValue;
        }

        return (int)cost;
    }

    /// <summary>
    /// Lifetime experience a general must have reached to rise from <paramref name="level"/> to the next level.
    /// The total is 100 × level × (level + 4). Training does not spend it. Training still pays the food price.
    /// </summary>
    public int GeneralExperienceToAdvance(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "General level must be at least 1.");
        }

        long cost = 100L * level * (level + 4);
        return cost > int.MaxValue ? int.MaxValue : (int)cost;
    }

    /// <summary>The structure that caps every other building.</summary>
    public StructureDefinition Headquarters { get; }

    /// <summary>The structure that handles generals.</summary>
    public StructureDefinition CommandHall { get; }

    /// <summary>The structure that defends the village.</summary>
    public StructureDefinition Gate { get; }

    /// <summary>Offer id of the general a new village starts with. Null starts with none.</summary>
    public string? StartingGeneralId { get; }

    /// <summary>Resources and goods the village can store.</summary>
    public IReadOnlyList<StockDefinition> Stocks { get; }

    /// <summary>Stock a new village starts with.</summary>
    public IReadOnlyList<GoodCost> Starting { get; }

    /// <summary>Structures a village can raise.</summary>
    public IReadOnlyList<StructureDefinition> Structures { get; }

    /// <summary>Structures a new village already has at level 1. They are not paid for.</summary>
    public IReadOnlyList<string> StartingStructures { get; }

    /// <summary>Unit types the village can recruit.</summary>
    public IReadOnlyList<RecruitOffer> Recruits { get; }

    /// <summary>Generals the village can recruit.</summary>
    public IReadOnlyList<GeneralOffer> Generals { get; }

    /// <summary>Level-1 training price. <see cref="TrainingPrice"/> is the food for each level.</summary>
    public IReadOnlyList<GoodCost> Training { get; }

    /// <summary>Food paid to train a general to each level, from level 1. Null pays <see cref="Training"/> at every level.</summary>
    public IReadOnlyList<int>? TrainingByLevel { get; }

    /// <summary>Food paid to train a general to <paramref name="level"/>. The list covers every level through 45.</summary>
    public IReadOnlyList<GoodCost> TrainingPrice(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "Training level must be at least 1.");
        }

        if (TrainingByLevel is null)
        {
            return Training;
        }

        int amount = level <= TrainingByLevel.Count ? TrainingByLevel[level - 1] : TrainingByLevel[TrainingByLevel.Count - 1];
        return [new GoodCost(FoodId, amount)];
    }

    /// <summary>Resources and goods sold for food.</summary>
    public IReadOnlyList<MarketStock> MarketStocks { get; }

    /// <summary>Items sold for food.</summary>
    public IReadOnlyList<MarketItem> MarketItems { get; }

    /// <summary>The stock with this id, or null when the rules do not name it.</summary>
    public StockDefinition? FindStock(string stockId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stockId);
        return _stocks.TryGetValue(stockId, out StockDefinition? stock) ? stock : null;
    }

    /// <summary>The structure with this id, or null when the rules do not name it.</summary>
    public StructureDefinition? FindStructure(string structureId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(structureId);
        return _structures.TryGetValue(structureId, out StructureDefinition? structure) ? structure : null;
    }

    /// <summary>The structure that recruits this unit type, or null when none does.</summary>
    public StructureDefinition? FindRecruiter(string unitTypeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        if (!_recruits.TryGetValue(unitTypeId, out RecruitOffer? offer))
        {
            return null;
        }

        return _recruiters.TryGetValue(offer.UnitClassId, out StructureDefinition? structure) ? structure : null;
    }

    /// <summary>Class id for this unit type. A type the village does not offer is its own class.</summary>
    public string ClassOf(string unitTypeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        return FindRecruit(unitTypeId)?.UnitClassId ?? unitTypeId;
    }

    /// <summary>The recruit offer for this unit type, or null when the village cannot recruit it.</summary>
    public RecruitOffer? FindRecruit(string unitTypeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        return _recruits.TryGetValue(unitTypeId, out RecruitOffer? offer) ? offer : null;
    }

    /// <summary>The general offer with this id, or null when the village cannot recruit it.</summary>
    public GeneralOffer? FindGeneral(string offerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(offerId);
        return _generals.TryGetValue(offerId, out GeneralOffer? offer) ? offer : null;
    }

    /// <summary>The market offer for this stock, or null when the market does not sell it.</summary>
    public MarketStock? FindMarketStock(string stockId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stockId);
        return _marketStocks.TryGetValue(stockId, out MarketStock? offer) ? offer : null;
    }

    /// <summary>The market offer for this item, or null when the market does not sell it.</summary>
    public MarketItem? FindMarketItem(string itemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        return _marketItems.TryGetValue(itemId, out MarketItem? offer) ? offer : null;
    }

    private void Validate(
        out StructureDefinition headquarters,
        out StructureDefinition commandHall,
        out StructureDefinition gate,
        out Dictionary<string, StructureDefinition> recruiters)
    {
        headquarters = One(StructureRole.Headquarters, "headquarters");
        commandHall = One(StructureRole.CommandHall, "command hall");
        gate = One(StructureRole.Gate, "gate");
        recruiters = new Dictionary<string, StructureDefinition>(StringComparer.Ordinal);
        if (_stocks.Count == 0)
        {
            throw new InvalidDataException("A village needs at least one stock.");
        }

        if (!_stocks.TryGetValue(SpecialId, out StockDefinition? special) || special.Kind != StockKind.Special)
        {
            throw new InvalidDataException($"Special stock '{SpecialId}' must be a special resource.");
        }

        if (!_stocks.TryGetValue(FoodId, out StockDefinition? food) || food.Kind != StockKind.Resource)
        {
            throw new InvalidDataException($"Food '{FoodId}' must be a resource.");
        }

        if (string.Equals(FoodId, SpecialId, StringComparison.Ordinal))
        {
            throw new InvalidDataException("Food and the special stock must be different.");
        }

        int specialProducers = 0;
        foreach (StructureDefinition structure in Structures)
        {
            if (structure.Role == StructureRole.Produce && string.Equals(structure.GoodId, SpecialId, StringComparison.Ordinal))
            {
                specialProducers++;
            }
        }

        if (specialProducers != 1)
        {
            throw new InvalidDataException($"One structure produces the special stock '{SpecialId}'.");
        }

        RequireCosts(Starting, "Starting stock", allowEmpty: true);
        RequireCosts(Training, "Training", allowEmpty: false);
        var started = new HashSet<string>(StringComparer.Ordinal);
        foreach (string structureId in StartingStructures)
        {
            if (!_structures.ContainsKey(structureId))
            {
                throw new InvalidDataException($"Starting structure '{structureId}' is not defined.");
            }

            if (!started.Add(structureId))
            {
                throw new InvalidDataException($"Starting structure '{structureId}' is listed twice.");
            }
        }

        if (!started.Contains(headquarters.Id))
        {
            foreach (string structureId in started)
            {
                if (_structures[structureId].Role != StructureRole.Headquarters)
                {
                    throw new InvalidDataException("A starting building cannot stand above the headquarters.");
                }
            }
        }

        int startingPoints = 0;
        foreach (string structureId in started)
        {
            StructureDefinition structure = _structures[structureId];
            if (structure.Role == StructureRole.Headquarters)
            {
                continue;
            }

            startingPoints += structure.ConstructionPoints;
        }

        if (startingPoints > StartingLevel)
        {
            throw new InvalidDataException($"Starting buildings spend {startingPoints} construction points, and the user starts at level {StartingLevel}.");
        }

        foreach (StructureDefinition structure in Structures)
        {
            if (structure.Role == StructureRole.Produce && !_stocks.ContainsKey(structure.GoodId!))
            {
                throw new InvalidDataException($"Structure '{structure.Id}' produces unknown stock '{structure.GoodId}'.");
            }

            if (structure.Role == StructureRole.Recruit)
            {
                string unitClass = structure.UnitTypeId!;
                bool offered = false;
                foreach (RecruitOffer offer in Recruits)
                {
                    if (string.Equals(offer.UnitClassId, unitClass, StringComparison.Ordinal))
                    {
                        offered = true;
                        break;
                    }
                }

                if (!offered)
                {
                    throw new InvalidDataException($"Structure '{structure.Id}' recruits '{unitClass}', which the village does not offer.");
                }

                if (!recruiters.TryAdd(unitClass, structure))
                {
                    throw new InvalidDataException($"Two structures recruit '{unitClass}'.");
                }
            }

            RequireCosts(structure.Cost, $"Structure '{structure.Id}'", allowEmpty: false);
            if (structure.Cost.Count != 1 || !string.Equals(structure.Cost[0].GoodId, FoodId, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"Structure '{structure.Id}' is bought with food.");
            }
        }

        foreach (RecruitOffer offer in Recruits)
        {
            if (!recruiters.ContainsKey(offer.UnitClassId))
            {
                throw new InvalidDataException($"No structure recruits '{offer.UnitTypeId}'.");
            }
        }

        foreach (GeneralOffer offer in Generals)
        {
            RequireCosts(offer.Cost, $"General '{offer.Id}'", allowEmpty: false);
        }

        if (StartingGeneralId is not null && !_generals.ContainsKey(StartingGeneralId))
        {
            throw new InvalidDataException($"Starting general '{StartingGeneralId}' is not defined.");
        }

        foreach (MarketStock offer in MarketStocks)
        {
            if (string.Equals(offer.StockId, SpecialId, StringComparison.Ordinal)
                || string.Equals(offer.StockId, FoodId, StringComparison.Ordinal))
            {
                throw new InvalidDataException($"The market cannot sell '{offer.StockId}'.");
            }

            if (!_stocks.ContainsKey(offer.StockId))
            {
                throw new InvalidDataException($"The market sells unknown stock '{offer.StockId}'.");
            }
        }
    }

    private StructureDefinition One(StructureRole role, string label)
    {
        StructureDefinition? found = null;
        foreach (StructureDefinition structure in Structures)
        {
            if (structure.Role != role)
            {
                continue;
            }

            if (found is not null)
            {
                throw new InvalidDataException($"A village has one {label}.");
            }

            found = structure;
        }

        if (found is null)
        {
            throw new InvalidDataException($"A village needs a {label}.");
        }

        return found;
    }

    private void RequireCosts(IReadOnlyList<GoodCost> costs, string label, bool allowEmpty)
    {
        if (costs.Count == 0 && !allowEmpty)
        {
            throw new InvalidDataException($"{label} needs a cost.");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (GoodCost cost in costs)
        {
            if (!_stocks.ContainsKey(cost.GoodId))
            {
                throw new InvalidDataException($"{label} spends unknown stock '{cost.GoodId}'.");
            }

            if (!seen.Add(cost.GoodId))
            {
                throw new InvalidDataException($"{label} spends '{cost.GoodId}' twice.");
            }
        }
    }

    private static T[] Copy<T>(IReadOnlyList<T> source, string name)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        var copy = new T[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            copy[i] = source[i] ?? throw new ArgumentException($"{name} contains a null entry.", name);
        }

        return copy;
    }

    private static string[] CopyIds(IReadOnlyList<string> source, string name)
    {
        ArgumentNullException.ThrowIfNull(source);
        var copy = new string[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(source[i]))
            {
                throw new ArgumentException($"{name} contains an empty id.", name);
            }

            copy[i] = source[i];
        }

        return copy;
    }

    private static Dictionary<string, T> Index<T>(IReadOnlyList<T> items, Func<T, string> id, string label)
    {
        var index = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (T item in items)
        {
            string key = id(item);
            if (!index.TryAdd(key, item))
            {
                throw new InvalidDataException($"Duplicate {label} '{key}'.");
            }
        }

        return index;
    }

    private static int[]? CopyTraining(IReadOnlyList<int>? source)
    {
        if (source is null)
        {
            return null;
        }

        if (source.Count != VillageLimits.MaxGeneralLevel)
        {
            throw new ArgumentException($"Training needs one food price for each of the {VillageLimits.MaxGeneralLevel} general levels.");
        }

        var copy = new int[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            if (source[i] < 1 || source[i] > VillageLimits.MaxPile)
            {
                throw new ArgumentOutOfRangeException(nameof(source), source[i], $"Training food must be from 1 through {VillageLimits.MaxPile}.");
            }

            copy[i] = source[i];
        }

        return copy;
    }
}
