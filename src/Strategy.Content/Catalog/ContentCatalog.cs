using System.Text.Json;
using Strategy.Content.Items;
using Strategy.Content.Maps;
using Strategy.Content.Rules;
using Strategy.Content.Skills;
using Strategy.Content.Terrain;
using Strategy.Content.Units;
using Strategy.Content.Villages;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Skills;
using Strategy.Core.Units;
using Strategy.Core.Villages;

namespace Strategy.Content.Catalog;

/// <summary>
/// Units, items, skills, maps, terrain, match rules, and the village loaded from the Data directory.
/// Rules, items, skills, units, maps, terrain, and the village each have their own loader.
/// </summary>
public sealed class ContentCatalog
{
    private readonly Dictionary<string, UnitTypeData> _units;
    private readonly Dictionary<string, Item> _items;
    private readonly Dictionary<string, Skill> _skills;
    private readonly Dictionary<string, MapTypeData> _maps;
    private readonly TerrainLibrary _terrain;

    private ContentCatalog(
        GameRules rules,
        Dictionary<string, UnitTypeData> units,
        Dictionary<string, Item> items,
        Dictionary<string, Skill> skills,
        Dictionary<string, MapTypeData> maps,
        TerrainLibrary terrain,
        VillageRules village,
        UnitGrowthExponents growth)
    {
        Rules = rules;
        _units = units;
        _items = items;
        _skills = skills;
        _maps = maps;
        _terrain = terrain;
        VillageRules = village;
        Growth = growth;
        UnitTypeIds = units.Keys.ToArray();
        MapIds = maps.Keys.ToArray();
    }

    /// <summary>Match rules from rules.json.</summary>
    public GameRules Rules { get; }

    /// <summary>Village rules shared by every player's village.</summary>
    public VillageRules VillageRules { get; }

    /// <summary>Global growth exponents. Movement does not grow. Mental is not defined yet.</summary>
    public UnitGrowthExponents Growth { get; }

    /// <summary>Unit type ids in file order.</summary>
    public IReadOnlyList<string> UnitTypeIds { get; }

    /// <summary>Map ids in file order.</summary>
    public IReadOnlyList<string> MapIds { get; }

    /// <summary>Terrain rules loaded from terrain.json, including built-in gaps content did not replace.</summary>
    public TerrainLibrary Terrain => _terrain;

    /// <summary>
    /// Loads a data directory. Expected layout: rules.json plus UnitClasses, UnitGrowth, Units, Items, Skills, Maps, Terrain, and Village folders.
    /// </summary>
    public static ContentCatalog Load(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        if (!Directory.Exists(dataDirectory))
        {
            throw new DirectoryNotFoundException($"Game data directory was not found: {dataDirectory}");
        }

        GameRules rules = RulesLoader.Load(dataDirectory);
        Dictionary<string, Item> items = ItemLoader.Load(dataDirectory);
        Dictionary<string, Skill> skills = SkillLoader.Load(dataDirectory);
        Dictionary<string, UnitTypeData> units = UnitLoader.Load(dataDirectory, skills, items);
        Dictionary<string, MapTypeData> maps = MapLoader.Load(dataDirectory, units);

        if (units.Count == 0)
        {
            throw new InvalidDataException("At least one unit definition is required.");
        }

        if (maps.Count == 0)
        {
            throw new InvalidDataException("At least one map definition is required.");
        }

        TerrainLibrary terrain = TerrainLoader.Load(dataDirectory);
        VillageRules village = VillageLoader.Load(dataDirectory, units, items);
        UnitGrowthExponents growth = GrowthLoader.Load(dataDirectory);
        return new ContentCatalog(rules, units, items, skills, maps, terrain, village, growth);
    }

    /// <summary>
    /// Loads content for startup. Content errors are returned in <paramref name="error"/>
    /// so the client can still open a fallback screen.
    /// </summary>
    public static bool TryLoad(string dataDirectory, out ContentCatalog? catalog, out string? error)
    {
        try
        {
            catalog = Load(dataDirectory);
            error = null;
            return true;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or ArgumentException or JsonException or FormatException)
        {
            catalog = null;
            error = exception.InnerException is null
                ? exception.Message
                : $"{exception.Message} {exception.InnerException.Message}";
            return false;
        }
    }

    /// <summary>
    /// Creates a fresh unit at <paramref name="level"/> and <paramref name="rank"/>, including its skills and equipment.
    /// Health, attack, defense, accuracy, evasion, and critical grow from the level-1 base, then take the rank percent.
    /// The same percent applies at every level. Movement and attack range stay at the level-1 values.
    /// Level is from 1 through 15. The default rank is <see cref="UnitRank.Recruit"/>. A village recruit uses the rank on its offer.
    /// </summary>
    public Unit CreateUnit(string unitTypeId, EntityId id, int ownerId, int level = 1, UnitRank rank = UnitRank.Recruit)
    {
        UnitTypeData type = GetUnit(unitTypeId);
        var stats = new UnitStats(
            UnitRanks.Apply(Develop(type, UnitGrowthStat.Health, level), rank),
            UnitRanks.Apply(Develop(type, UnitGrowthStat.Attack, level), rank),
            UnitRanks.Apply(Develop(type, UnitGrowthStat.Defense, level), rank),
            type.Movement,
            type.Range,
            UnitRanks.Apply(Develop(type, UnitGrowthStat.Accuracy, level), rank),
            UnitRanks.Apply(Develop(type, UnitGrowthStat.Evasion, level), rank),
            UnitRanks.Apply(Develop(type, UnitGrowthStat.Critical, level), rank),
            type.Mental,
            type.MinimumRange);
        var unit = new Unit(id, type.Id, type.Name, stats, ownerId, level, type.Class, rank);
        foreach (string skillId in type.SkillIds)
        {
            unit.Learn(GetSkill(skillId));
        }

        foreach (string itemId in type.ItemIds)
        {
            unit.Equip(GetItem(itemId));
        }

        return unit;
    }

    /// <summary>
    /// Opens one player's village on the shared rules.
    /// Units recruited into it should take their ids from <paramref name="ids"/> so a battle can tell them apart.
    /// </summary>
    public Village CreateVillage(int ownerId, string name, EntityIdGenerator ids)
    {
        return new Village(ownerId, name, VillageRules, ids, VillageRules.StartingLevel);
    }

    /// <summary>Display name of a unit type.</summary>
    public string GetUnitName(string unitTypeId)
    {
        return GetUnit(unitTypeId).Name;
    }

    /// <summary>Arm a unit type belongs to.</summary>
    public UnitClass GetUnitClass(string unitTypeId)
    {
        return GetUnit(unitTypeId).Class;
    }

    /// <summary>Passive and starting effects declared on the unit type.</summary>
    public IReadOnlyList<EffectDefinition> GetUnitEffects(string unitTypeId)
    {
        return GetUnit(unitTypeId).Effects;
    }

    /// <summary>Starting units authored on a map. Empty when the map names none.</summary>
    public IReadOnlyList<UnitDeployment> GetDeployments(string mapId)
    {
        return GetMap(mapId).Deployments;
    }

    /// <summary>Buildings authored on a map. Every deployed owner has one base.</summary>
    public IReadOnlyList<BuildingPlacement> GetBuildings(string mapId)
    {
        return GetMap(mapId).Buildings;
    }

    /// <summary>Builds a map with default terrain filled in around the authored overrides.</summary>
    public GameMap CreateMap(string mapId)
    {
        MapTypeData definition = GetMap(mapId);
        if (definition.Width < 1 || definition.Height < 1
            || definition.Width > RuleLimits.MaxMapColumns
            || definition.Height > RuleLimits.MaxMapRows)
        {
            throw new InvalidDataException($"Map size is invalid for '{definition.Id}'.");
        }

        int area = checked(definition.Width * definition.Height);
        var tiles = new List<MapTile>(area);
        for (int y = 0; y < definition.Height; y++)
        {
            for (int x = 0; x < definition.Width; x++)
            {
                HexCoord position = HexCoord.FromOddR(x, y);
                if (!definition.Overrides.TryGetValue(position, out MapTile? tile))
                {
                    tile = new MapTile(position, definition.DefaultTerrain, definition.DefaultMovementCost);
                }

                TerrainDefinition rules = _terrain.Get(tile.Terrain);
                tiles.Add(new MapTile(tile.Position, tile.Terrain, tile.MovementCost, rules.Passable));
            }
        }

        return new GameMap(definition.Id, definition.Name, definition.Width, definition.Height, tiles);
    }

    /// <summary>Returns the item definition with this id.</summary>
    public Item GetItem(string itemId)
    {
        if (!_items.TryGetValue(itemId, out Item? item))
        {
            throw new ArgumentException($"Unknown item '{itemId}'.", nameof(itemId));
        }

        return item;
    }

    /// <summary>Returns the skill definition with this id.</summary>
    public Skill GetSkill(string skillId)
    {
        if (!_skills.TryGetValue(skillId, out Skill? skill))
        {
            throw new ArgumentException($"Unknown skill '{skillId}'.", nameof(skillId));
        }

        return skill;
    }

    private int Develop(UnitTypeData type, UnitGrowthStat stat, int level)
    {
        int baseStat = stat switch
        {
            UnitGrowthStat.Health => type.MaxHealth,
            UnitGrowthStat.Attack => type.Attack,
            UnitGrowthStat.Defense => type.Defense,
            UnitGrowthStat.Accuracy => type.Accuracy,
            UnitGrowthStat.Evasion => type.Evasion,
            UnitGrowthStat.Critical => type.Critical,
            _ => throw new ArgumentOutOfRangeException(nameof(stat), stat, "Growth stat is not defined.")
        };
        return UnitStatGrowth.Develop(baseStat, type.Growth.For(stat), Growth.For(stat), level);
    }

    private UnitTypeData GetUnit(string unitTypeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        if (!_units.TryGetValue(unitTypeId, out UnitTypeData? unit))
        {
            throw new ArgumentException($"Unknown unit type '{unitTypeId}'.", nameof(unitTypeId));
        }

        return unit;
    }

    private MapTypeData GetMap(string mapId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mapId);
        if (!_maps.TryGetValue(mapId, out MapTypeData? map))
        {
            throw new ArgumentException($"Unknown map '{mapId}'.", nameof(mapId));
        }

        return map;
    }
}

