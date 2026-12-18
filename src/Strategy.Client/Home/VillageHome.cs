using Strategy.Content;
using Strategy.Content.Catalog;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Units;
using Strategy.Core.Villages;

namespace Strategy.Client.Home;

/// <summary>
/// The player's village for this session. The village screen and a campaign share it,
/// so leaving the field does not discard the home.
/// </summary>
public sealed class VillageHome
{
    private VillageHome(ContentCatalog? catalog, Village? village, EntityIdGenerator ids, string? loadError)
    {
        Catalog = catalog;
        Village = village;
        Ids = ids;
        LoadError = loadError;
    }

    /// <summary>Loaded content, or null when the data directory could not be read.</summary>
    public ContentCatalog? Catalog { get; }

    /// <summary>The player's village, or null when content did not load.</summary>
    public Village? Village { get; }

    /// <summary>Issues ids for units recruited here and for anything that later shares a battle with them.</summary>
    public EntityIdGenerator Ids { get; }

    /// <summary>Why content did not load, or null when the village is open.</summary>
    public string? LoadError { get; }

    /// <summary>Opens the shared village rules and one village for the player.</summary>
    public static VillageHome Open(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        var ids = new EntityIdGenerator();
        if (!ContentCatalog.TryLoad(dataDirectory, out ContentCatalog? catalog, out string? error) || catalog is null)
        {
            return new VillageHome(null, null, ids, error ?? "Game data did not load.");
        }

        Village village = catalog.CreateVillage(0, "Home", ids);
        return new VillageHome(catalog, village, ids, loadError: null);
    }

    /// <summary>A sentence for a village command, accepted or refused.</summary>
    public static string Describe(VillageResult result)
    {
        return result.Refusal switch
        {
            VillageRefusal.None => "Done.",
            VillageRefusal.NotOwned => "That does not belong to this village.",
            VillageRefusal.WrongOwner => "That belongs to another player.",
            VillageRefusal.CannotAfford => "Not enough food.",
            VillageRefusal.NeedExperience => "That general has not earned enough experience.",
            VillageRefusal.RosterFull => "That building has no room left.",
            VillageRefusal.NeedPopulation => "The headquarters has no free population.",
            VillageRefusal.GeneralCap => "The command hall cannot hold another general.",
            VillageRefusal.Unknown => "That is not offered here.",
            VillageRefusal.AlreadyPresent => "That is already in the village.",
            VillageRefusal.Defeated => "A defeated unit cannot do that.",
            VillageRefusal.AlreadyAppointed => "That general or unit is already paired.",
            VillageRefusal.AlreadyKnown => "That general already knows that skill.",
            VillageRefusal.NotAppointed => "That unit has no general.",
            VillageRefusal.Away => "That unit is away on campaign.",
            VillageRefusal.NotAway => "That unit is already at home.",
            VillageRefusal.MaxLevel => "That is already at its highest level.",
            VillageRefusal.LevelCap => "Your level is not high enough for that.",
            VillageRefusal.HeadquartersCap => "Raise the headquarters before that building can go higher.",
            VillageRefusal.HeadquartersWaiting => "Every other building has to match the headquarters first.",
            VillageRefusal.NeedConstruction => "You need another construction point.",
            VillageRefusal.BattleLocked => "That unit is still locked to a battle.",
            VillageRefusal.EmptyMarch => "A march needs at least one unit.",
            VillageRefusal.Duplicate => "That unit was listed twice.",
            VillageRefusal.SlotTaken => "That unit already has an item in that slot.",
            VillageRefusal.NeedStructure => "The building for that is not standing yet.",
            VillageRefusal.NeedLevel => "That building is not high enough for that unit.",
            VillageRefusal.WrongRank => "That unit does not start at its recruiting rank.",
            _ => "That could not be done."
        };
    }

    /// <summary>Adds one day of farm and mine output.</summary>
    public string Produce()
    {
        Village village = RequireVillage();
        village.Produce();
        return $"Day {village.Day}. The farm and the mine added their yield.";
    }

    /// <summary>Builds a structure at level 1, or raises one that is already standing.</summary>
    public string Raise(string structureId)
    {
        Village village = RequireVillage();
        VillageResult result = village.TryRaise(structureId);
        if (!result.Accepted)
        {
            return Describe(result);
        }

        VillageStructure structure = village.Structures.First(standing => standing.Id == structureId);
        return $"{structure.Definition.Name} is level {structure.Level}.";
    }

    /// <summary>Recruits one unit of that type into the roster.</summary>
    public string Recruit(string unitTypeId)
    {
        Village village = RequireVillage();
        ContentCatalog catalog = RequireCatalog();
        UnitRank rank = village.Rules.FindRecruit(unitTypeId)?.Rank ?? UnitRank.Recruit;
        Unit unit = catalog.CreateUnit(unitTypeId, Ids.Next(), village.OwnerId, rank: rank);
        VillageResult result = village.TryRecruit(unit);
        return result.Accepted ? $"{unit.Name} joined the roster." : Describe(result);
    }

    /// <summary>Pays for another general of that offer.</summary>
    public string HireGeneral(string offerId)
    {
        Village village = RequireVillage();
        VillageResult result = village.TryRecruitGeneral(offerId, out General? general);
        return result.Accepted && general is not null
            ? $"{general.Name} joined the command hall."
            : Describe(result);
    }

    /// <summary>Trains a general when their experience and the food price both allow it.</summary>
    public string Train(General general)
    {
        VillageResult result = RequireVillage().TryTrain(general);
        return result.Accepted ? $"{general.Name} is level {general.Level}." : Describe(result);
    }

    /// <summary>Appoints a free general to a unit at home.</summary>
    public string Appoint(General general, Unit unit)
    {
        VillageResult result = RequireVillage().TryAppoint(general, unit);
        return result.Accepted ? $"{general.Name} commands {unit.Name}." : Describe(result);
    }

    /// <summary>Clears the general appointed to a unit at home.</summary>
    public string Relieve(Unit unit)
    {
        General? general = unit.General;
        VillageResult result = RequireVillage().TryRelieve(unit);
        return result.Accepted
            ? $"{general?.Name ?? "The general"} no longer commands {unit.Name}."
            : Describe(result);
    }

    /// <summary>Buys one copy of a market item into the armory.</summary>
    public string BuyItem(string itemId)
    {
        Village village = RequireVillage();
        ContentCatalog catalog = RequireCatalog();
        Item item = catalog.GetItem(itemId);
        VillageResult result = village.TryBuyItem(item);
        return result.Accepted ? $"{item.Name} is in the armory." : Describe(result);
    }

    /// <summary>Equips an armory item onto a unit at home.</summary>
    public string Equip(Unit unit, Item item)
    {
        VillageResult result = RequireVillage().TryEquip(unit, item);
        return result.Accepted ? $"{unit.Name} equipped {item.Name}." : Describe(result);
    }

    private Village RequireVillage()
    {
        return Village ?? throw new InvalidOperationException(LoadError ?? "The village is not open.");
    }

    private ContentCatalog RequireCatalog()
    {
        return Catalog ?? throw new InvalidOperationException(LoadError ?? "Game data is not loaded.");
    }
}
