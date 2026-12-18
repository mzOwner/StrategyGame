using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Core.Villages;

/// <summary>
/// One player's home. The player recruits units, produces resources, appoints and trains generals,
/// buys stock and items, and marches a force into a battle.
/// Infantry come from the barracks, cavalry from the stable, archers from archery, and siege weapons from the siege workshop.
/// Every type in a class shares that building's room.
/// Each type unlocks at its own level of that building, and a new recruit starts at that type's rank. The unit's own level stays 1.
/// The farm produces food and the mine produces diamond. The command hall handles generals. The gate is the village hit points.
/// The headquarters caps every other building: nothing can be raised above the headquarters level.
/// The headquarters itself rises only when every other building is standing at its level.
/// Each user level grants one construction point and also caps every building at that level.
/// A building spends one construction point per level. The headquarters spends two.
/// Buying or raising a building is paid in food.
/// A refused command leaves the village unchanged.
/// Units away on campaign still count against the roster. A general away with them cannot be trained.
/// Coming home releases the battle's fixed stats so the unit can be appointed and can fight again.
/// A unit that dies on campaign is lost. Its general stays, unassigned. Wounds come home with a survivor.
/// </summary>
public sealed class Village
{
    private readonly Stockpile _stock = new();
    private readonly List<VillageStructure> _structures = [];
    private readonly List<Unit> _home = [];
    private readonly List<Unit> _away = [];
    private readonly List<General> _generals = [];
    private readonly List<Item> _armory = [];
    private readonly HashSet<Match> _settledBattles = [];
    private readonly EntityIdGenerator _ids;

    /// <summary>
    /// Opens a village for <paramref name="ownerId"/> at <paramref name="level"/>.
    /// <paramref name="ids"/> issues generals recruited here. Units recruited into the village should take their ids from the same generator
    /// when those units will share a battle with anything else that generator numbers.
    /// A new village is level 1 and already has its headquarters at level 1. That first level is not paid for.
    /// Each later headquarters level costs two construction points. The other buildings are built later.
    /// </summary>
    public Village(int ownerId, string name, VillageRules rules, EntityIdGenerator ids, int level = 1)
    {
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (level < 1 || level > VillageLimits.MaxUserLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"User level must be from 1 through {VillageLimits.MaxUserLevel}.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(ids);
        OwnerId = ownerId;
        Name = name;
        Rules = rules;
        _ids = ids;
        Level = level;
        Day = 1;
        foreach (GoodCost pile in rules.Starting)
        {
            _stock.Set(pile.GoodId, pile.Amount);
        }

        foreach (string structureId in rules.StartingStructures)
        {
            StructureDefinition definition = rules.FindStructure(structureId)
                ?? throw new InvalidDataException($"Starting structure '{structureId}' is not defined.");
            _structures.Add(new VillageStructure(definition, 1));
        }

        if (rules.StartingGeneralId is string offerId)
        {
            GeneralOffer offer = rules.FindGeneral(offerId)
                ?? throw new InvalidDataException($"Starting general '{offerId}' is not defined.");
            _generals.Add(CreateGeneral(offer));
        }

        bool giftedHeadquarters = _structures.Count == 1 && FindStructure(Rules.Headquarters.Id) is not null;
        if (ConstructionSpent > Level && !giftedHeadquarters)
        {
            throw new InvalidOperationException($"Starting buildings spend {ConstructionSpent} construction points, and the user has {Level}.");
        }

        int headquartersLevel = FindStructure(Rules.Headquarters.Id)?.Level ?? 0;
        foreach (VillageStructure structure in _structures)
        {
            if (structure.Definition.Role != StructureRole.Headquarters && structure.Level > headquartersLevel)
            {
                throw new InvalidOperationException($"'{structure.Id}' cannot stand above the headquarters.");
            }
        }
    }

    /// <summary>Player that owns this village. Recruited units and generals use this id.</summary>
    public int OwnerId { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Economy this village runs.</summary>
    public VillageRules Rules { get; }

    /// <summary>One-based day. Production advances it after adding that day's yield.</summary>
    public int Day { get; private set; }

    /// <summary>The user's level. It caps every building and grants one construction point per level.</summary>
    public int Level { get; private set; }

    /// <summary>Construction points earned. The user gains one at each level, including the first.</summary>
    public int ConstructionPoints => Level;

    /// <summary>Construction points spent by standing buildings.</summary>
    public int ConstructionSpent
    {
        get
        {
            int spent = 0;
            foreach (VillageStructure structure in _structures)
            {
                int levels = structure.Level;
                if (structure.Definition.Role == StructureRole.Headquarters)
                {
                    levels -= 1;
                }

                if (levels > 0)
                {
                    spent = RuleLimits.SaturatingAdd(spent, RuleLimits.SaturatingMultiply(levels, structure.Definition.ConstructionPoints));
                }
            }

            return spent;
        }
    }

    /// <summary>Construction points left to spend.</summary>
    public int ConstructionAvailable => Math.Max(0, ConstructionPoints - ConstructionSpent);

    /// <summary>Units waiting at home, in recruit order.</summary>
    public IReadOnlyList<Unit> UnitsAtHome => _home;

    /// <summary>Units marched to a campaign, in march order.</summary>
    public IReadOnlyList<Unit> UnitsAway => _away;

    /// <summary>Generals of this village, including those commanding a unit.</summary>
    public IReadOnlyList<General> Generals => _generals;

    /// <summary>Structures standing here, including those the village started with.</summary>
    public IReadOnlyList<VillageStructure> Structures => _structures;

    /// <summary>Items bought and not yet equipped.</summary>
    public IReadOnlyList<Item> Armory => _armory;

    /// <summary>Room across the standing barracks, stable, archery, and siege workshop.</summary>
    public int RosterCap
    {
        get
        {
            int cap = 0;
            foreach (VillageStructure structure in _structures)
            {
                if (structure.Definition.Role != StructureRole.Recruit)
                {
                    continue;
                }

                cap = RuleLimits.SaturatingAdd(cap, RuleLimits.SaturatingMultiply(structure.Definition.RoomPerLevel, structure.Level));
            }

            return cap;
        }
    }

    /// <summary>
    /// Population the headquarters can hold. Zero when the headquarters is not standing.
    /// The authored list is 14 at level 1 and 1,680 at level 15. A flat headquarters adds its population once per level.
    /// </summary>
    public int PopulationCap
    {
        get
        {
            VillageStructure? headquarters = FindStructure(Rules.Headquarters.Id);
            if (headquarters is null)
            {
                return 0;
            }

            return headquarters.Definition.PopulationAt(headquarters.Level);
        }
    }

    /// <summary>Population used by units at home and units away. Each unit pays for its type, level, and rank.</summary>
    public int Population
    {
        get
        {
            int used = 0;
            foreach (Unit unit in _home)
            {
                used = RuleLimits.SaturatingAdd(used, PopulationOf(unit));
            }

            foreach (Unit unit in _away)
            {
                used = RuleLimits.SaturatingAdd(used, PopulationOf(unit));
            }

            return used;
        }
    }

    /// <summary>
    /// Generals the command hall can hold. Zero when the command hall is not standing.
    /// </summary>
    public int GeneralCap
    {
        get
        {
            VillageStructure? hall = FindStructure(Rules.CommandHall.Id);
            if (hall is null)
            {
                return 0;
            }

            return RuleLimits.SaturatingMultiply(Rules.CommandHall.GeneralsPerLevel, hall.Level);
        }
    }

    /// <summary>
    /// Hit points of the village, from the gate. Zero when the gate is not standing.
    /// </summary>
    public int HitPoints
    {
        get
        {
            VillageStructure? gate = FindStructure(Rules.Gate.Id);
            if (gate is null)
            {
                return 0;
            }

            return gate.Definition.HitPointsAt(gate.Level);
        }
    }

    /// <summary>Units at home plus units away on campaign.</summary>
    public int RosterCount => _home.Count + _away.Count;

    private int PopulationOf(Unit unit)
    {
        return Rules.FindRecruit(unit.UnitTypeId)?.PopulationAt(unit.Level, unit.Rank) ?? 1;
    }

    /// <summary>How much of <paramref name="stockId"/> the village holds. An unknown stock is rejected.</summary>
    public int GetStock(string stockId)
    {
        if (Rules.FindStock(stockId) is null)
        {
            throw new ArgumentException($"Unknown stock '{stockId}'.", nameof(stockId));
        }

        return _stock.Get(stockId);
    }

    /// <summary>
    /// Room for <paramref name="unitTypeId"/> in the structure that recruits its class.
    /// Zero when that structure is not standing, or when no structure recruits the type.
    /// </summary>
    public int RoomFor(string unitTypeId)
    {
        StructureDefinition? definition = Rules.FindRecruiter(unitTypeId);
        if (definition is null)
        {
            return 0;
        }

        VillageStructure? standing = FindStructure(definition.Id);
        if (standing is null)
        {
            return 0;
        }

        return RuleLimits.SaturatingMultiply(definition.RoomPerLevel, standing.Level);
    }

    /// <summary>The unit this general commands, at home or away, or null when the general is free.</summary>
    public Unit? CommandOf(General general)
    {
        ArgumentNullException.ThrowIfNull(general);
        return FindCommand(general.Id);
    }

    /// <summary>
    /// Adds one day of output from every structure, then advances the day.
    /// The farm's food for the day is the amount authored for that farm level.
    /// Mine diamond is the authored yield multiplied by the mine's level.
    /// </summary>
    public void Produce()
    {
        foreach (VillageStructure structure in _structures)
        {
            StructureDefinition definition = structure.Definition;
            if (definition.Role != StructureRole.Produce || definition.GoodId is null)
            {
                continue;
            }

            _stock.Add(definition.GoodId, definition.YieldAt(structure.Level));
        }

        if (Day < int.MaxValue)
        {
            Day++;
        }
    }

    /// <summary>
    /// Adds <paramref name="unit"/> to the roster. The unit takes population from the headquarters.
    /// The population is the offer's cost at this unit's level and rank.
    /// The unit's type must be offered by a standing structure: barracks, stable, archery, or siege workshop.
    /// That structure's level is how many units of its class the village can keep, and it must also reach the level that opens this type.
    /// The unit's rank must be the rank that type starts at. Its own level stays whatever the caller built.
    /// The food price depends on the unit's level and its training quality, and that price is not defined yet, so recruiting does not spend food.
    /// </summary>
    public VillageResult TryRecruit(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (unit.Stats.HasBattleMaximum)
        {
            return Refuse(VillageRefusal.BattleLocked);
        }

        if (!unit.IsAlive)
        {
            return Refuse(VillageRefusal.Defeated);
        }

        if (unit.OwnerId != OwnerId)
        {
            return Refuse(VillageRefusal.WrongOwner);
        }

        if (unit.General is not null)
        {
            return Refuse(VillageRefusal.AlreadyAppointed);
        }

        if (IdInUse(unit.Id))
        {
            return Refuse(VillageRefusal.AlreadyPresent);
        }

        RecruitOffer? offer = Rules.FindRecruit(unit.UnitTypeId);
        if (offer is null)
        {
            return Refuse(VillageRefusal.Unknown);
        }

        if (Rules.FindRecruiter(unit.UnitTypeId) is not StructureDefinition recruiter || FindStructure(recruiter.Id) is not VillageStructure house)
        {
            return Refuse(VillageRefusal.NeedStructure);
        }

        if (house.Level < offer.Level)
        {
            return Refuse(VillageRefusal.NeedLevel);
        }

        if (unit.Rank != offer.Rank)
        {
            return Refuse(VillageRefusal.WrongRank);
        }

        if (CountOf(unit.UnitTypeId) >= RoomFor(unit.UnitTypeId))
        {
            return Refuse(VillageRefusal.RosterFull);
        }

        if (RuleLimits.SaturatingAdd(Population, offer.PopulationAt(unit.Level, unit.Rank)) > PopulationCap)
        {
            return Refuse(VillageRefusal.NeedPopulation);
        }

        _home.Add(unit);
        return VillageResult.Ok;
    }

    /// <summary>
    /// Pays the offer and adds a general. The command hall must be standing, and its level limits how many generals the village keeps.
    /// The starting general does not use this and was not paid for.
    /// </summary>
    public VillageResult TryRecruitGeneral(string offerId, out General? general)
    {
        general = null;
        GeneralOffer? offer = Rules.FindGeneral(offerId);
        if (offer is null)
        {
            return Refuse(VillageRefusal.Unknown);
        }

        if (FindStructure(Rules.CommandHall.Id) is null)
        {
            return Refuse(VillageRefusal.NeedStructure);
        }

        if (_generals.Count >= GeneralCap)
        {
            return Refuse(VillageRefusal.GeneralCap);
        }

        if (!_stock.TryPay(offer.Cost))
        {
            return Refuse(VillageRefusal.CannotAfford);
        }

        general = CreateGeneral(offer);
        _generals.Add(general);
        return VillageResult.Ok;
    }

    /// <summary>Appoints a free general to a unit at home. The command hall must be standing. One general commands one unit.</summary>
    public VillageResult TryAppoint(General general, Unit unit)
    {
        ArgumentNullException.ThrowIfNull(general);
        ArgumentNullException.ThrowIfNull(unit);
        if (!Owns(general))
        {
            return Refuse(VillageRefusal.NotOwned);
        }

        if (!ReferenceEquals(Find(_home, unit.Id), unit))
        {
            return Find(_away, unit.Id) is not null
                ? Refuse(VillageRefusal.Away)
                : Refuse(VillageRefusal.NotOwned);
        }

        if (unit.Stats.HasBattleMaximum)
        {
            return Refuse(VillageRefusal.BattleLocked);
        }

        if (FindStructure(Rules.CommandHall.Id) is null)
        {
            return Refuse(VillageRefusal.NeedStructure);
        }

        if (FindCommand(general.Id) is not null || unit.General is not null)
        {
            return Refuse(VillageRefusal.AlreadyAppointed);
        }

        unit.Appoint(general);
        return VillageResult.Ok;
    }

    /// <summary>Clears the general appointed to a unit at home. The command hall must be standing.</summary>
    public VillageResult TryRelieve(Unit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (!ReferenceEquals(Find(_home, unit.Id), unit))
        {
            return Find(_away, unit.Id) is not null
                ? Refuse(VillageRefusal.Away)
                : Refuse(VillageRefusal.NotOwned);
        }

        if (unit.Stats.HasBattleMaximum)
        {
            return Refuse(VillageRefusal.BattleLocked);
        }

        if (FindStructure(Rules.CommandHall.Id) is null)
        {
            return Refuse(VillageRefusal.NeedStructure);
        }

        if (unit.General is null)
        {
            return Refuse(VillageRefusal.NotAppointed);
        }

        unit.Relieve();
        return VillageResult.Ok;
    }

    /// <summary>
    /// Raises the general one level when their lifetime experience has reached the total for that level and the village can pay the food.
    /// The experience stays. The food is spent. A general cannot pass three times the command hall level.
    /// A general commanding a unit on campaign stays at the level they marched with.
    /// </summary>
    public VillageResult TryTrain(General general)
    {
        ArgumentNullException.ThrowIfNull(general);
        if (!Owns(general))
        {
            return Refuse(VillageRefusal.NotOwned);
        }

        Unit? command = FindCommand(general.Id);
        if (command is not null && Find(_away, command.Id) is not null)
        {
            return Refuse(VillageRefusal.Away);
        }

        if (command is not null && command.Stats.HasBattleMaximum)
        {
            return Refuse(VillageRefusal.BattleLocked);
        }

        if (FindStructure(Rules.CommandHall.Id) is null)
        {
            return Refuse(VillageRefusal.NeedStructure);
        }

        if (general.Level >= GeneralLevelCap || general.Level >= RuleLimits.MaxLevel)
        {
            return Refuse(VillageRefusal.MaxLevel);
        }

        int experience = Rules.GeneralExperienceToAdvance(general.Level);
        if (general.Experience < experience)
        {
            return Refuse(VillageRefusal.NeedExperience);
        }

        if (!_stock.TryPay(Rules.TrainingPrice(general.Level + 1)))
        {
            return Refuse(VillageRefusal.CannotAfford);
        }

        general.RaiseLevel();
        return VillageResult.Ok;
    }

    /// <summary>Highest general level this village can train. Three times the command hall level.</summary>
    public int GeneralLevelCap
    {
        get
        {
            int hall = FindStructure(Rules.CommandHall.Id)?.Level ?? 0;
            return RuleLimits.SaturatingMultiply(3, hall);
        }
    }

    /// <summary>
    /// Highest skill level a general can hold.
    /// It is the command hall level, and also one third of the general's level, whichever is lower.
    /// </summary>
    public int SkillLevelCap(General general)
    {
        ArgumentNullException.ThrowIfNull(general);
        int hall = FindStructure(Rules.CommandHall.Id)?.Level ?? 0;
        return Math.Min(hall, general.Level / 3);
    }

    /// <summary>
    /// Teaches <paramref name="skill"/> at level 1 and pays the diamond for that first level.
    /// The command hall must be standing, and the skill level cap must allow level 1.
    /// </summary>
    public VillageResult TryLearnSkill(General general, Skill skill)
    {
        ArgumentNullException.ThrowIfNull(general);
        ArgumentNullException.ThrowIfNull(skill);
        VillageResult? blocked = SkillChangeBlocked(general);
        if (blocked is not null)
        {
            return blocked.Value;
        }

        if (general.Knows(skill.Id))
        {
            return Refuse(VillageRefusal.AlreadyKnown);
        }

        if (SkillLevelCap(general) < 1)
        {
            return Refuse(VillageRefusal.MaxLevel);
        }

        if (!TryPaySkill(1))
        {
            return Refuse(VillageRefusal.CannotAfford);
        }

        general.Learn(skill);
        return VillageResult.Ok;
    }

    /// <summary>Pays the diamond for the next skill level and raises it by one, up to <see cref="SkillLevelCap"/>.</summary>
    public VillageResult TryRaiseSkillLevel(General general, string skillId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skillId);
        ArgumentNullException.ThrowIfNull(general);
        VillageResult? blocked = SkillChangeBlocked(general);
        if (blocked is not null)
        {
            return blocked.Value;
        }

        if (!general.Knows(skillId))
        {
            return Refuse(VillageRefusal.Unknown);
        }

        if (general.SkillLevelOf(skillId) >= SkillLevelCap(general))
        {
            return Refuse(VillageRefusal.MaxLevel);
        }

        if (!TryPaySkill(general.SkillLevelOf(skillId) + 1))
        {
            return Refuse(VillageRefusal.CannotAfford);
        }

        general.RaiseSkillLevel(skillId);
        return VillageResult.Ok;
    }

    private bool TryPaySkill(int level)
    {
        return _stock.TryPay([new GoodCost(Rules.SpecialId, Rules.SkillDiamondCost(level))]);
    }

    private VillageResult? SkillChangeBlocked(General general)
    {
        if (!Owns(general))
        {
            return Refuse(VillageRefusal.NotOwned);
        }

        Unit? command = FindCommand(general.Id);
        if (command is not null && Find(_away, command.Id) is not null)
        {
            return Refuse(VillageRefusal.Away);
        }

        if (command is not null && command.Stats.HasBattleMaximum)
        {
            return Refuse(VillageRefusal.BattleLocked);
        }

        if (FindStructure(Rules.CommandHall.Id) is null)
        {
            return Refuse(VillageRefusal.NeedStructure);
        }

        return null;
    }

    /// <summary>
    /// Pays the food authored for the level being reached, and one step of construction, then gains a level.
    /// The first payment builds it at level 1. Each level has its own food price.
    /// The next level cannot pass the user's level, and it cannot pass the headquarters.
    /// The headquarters rises only when every other building is standing at its level.
    /// A building spends one construction point. Each headquarters level after the opening level spends two.
    /// </summary>
    public VillageResult TryRaise(string structureId)
    {
        StructureDefinition? definition = Rules.FindStructure(structureId);
        if (definition is null)
        {
            return Refuse(VillageRefusal.Unknown);
        }

        VillageStructure? standing = FindStructure(structureId);
        int nextLevel = standing is null ? 1 : standing.Level + 1;
        if (standing is not null && standing.Level >= definition.MaxLevel)
        {
            return Refuse(VillageRefusal.MaxLevel);
        }

        if (definition.Role == StructureRole.Headquarters)
        {
            if (standing is not null && !OthersMatchHeadquarters())
            {
                return Refuse(VillageRefusal.HeadquartersWaiting);
            }
        }
        else
        {
            int headquartersLevel = FindStructure(Rules.Headquarters.Id)?.Level ?? 0;
            if (nextLevel > headquartersLevel)
            {
                return Refuse(VillageRefusal.HeadquartersCap);
            }
        }

        if (nextLevel > Level)
        {
            return Refuse(VillageRefusal.LevelCap);
        }

        if (ConstructionAvailable < PointsToRaise(definition, standing))
        {
            return Refuse(VillageRefusal.NeedConstruction);
        }

        if (!_stock.TryPay([new GoodCost(Rules.FoodId, definition.FoodAt(nextLevel))]))
        {
            return Refuse(VillageRefusal.CannotAfford);
        }

        if (standing is null)
        {
            _structures.Add(new VillageStructure(definition, 1));
        }
        else
        {
            standing.Level++;
        }

        return VillageResult.Ok;
    }

    /// <summary>
    /// Adds experience earned by units and by generals. Both amounts count toward the user's level.
    /// <see cref="VillageRules.ExperienceToAdvance"/> is the cost of the next level, up to the level cap.
    /// </summary>
    public void GainExperience(int unitExperience, int generalExperience)
    {
        if (unitExperience < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitExperience), unitExperience, "Experience cannot be negative.");
        }

        if (generalExperience < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(generalExperience), generalExperience, "Experience cannot be negative.");
        }

        Experience = RuleLimits.SaturatingAdd(Experience, RuleLimits.SaturatingAdd(unitExperience, generalExperience));
        while (Level < VillageLimits.MaxUserLevel)
        {
            int cost = Rules.ExperienceToAdvance(Level);
            if (Experience < cost)
            {
                break;
            }

            Experience -= cost;
            Level++;
        }
    }

    /// <summary>Experience the user has gained and not yet spent on a level.</summary>
    public int Experience { get; private set; }

    /// <summary>Raises the user's level by one and grants one construction point.</summary>
    public void RaiseLevel()
    {
        if (Level >= VillageLimits.MaxUserLevel)
        {
            throw new InvalidOperationException($"User level cannot pass {VillageLimits.MaxUserLevel}.");
        }

        Level++;
    }

    /// <summary>Spends food and adds the market's amount of that resource or good.</summary>
    public VillageResult TryBuyStock(string stockId)
    {
        MarketStock? offer = Rules.FindMarketStock(stockId);
        if (offer is null)
        {
            return Refuse(VillageRefusal.Unknown);
        }

        if (!_stock.TryPay([new GoodCost(Rules.FoodId, offer.Price)]))
        {
            return Refuse(VillageRefusal.CannotAfford);
        }

        _stock.Add(offer.StockId, offer.Amount);
        return VillageResult.Ok;
    }

    /// <summary>Spends food and puts one item in the armory. The item's id must be on sale.</summary>
    public VillageResult TryBuyItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        MarketItem? offer = Rules.FindMarketItem(item.Id);
        if (offer is null)
        {
            return Refuse(VillageRefusal.Unknown);
        }

        if (!_stock.TryPay([new GoodCost(Rules.FoodId, offer.Price)]))
        {
            return Refuse(VillageRefusal.CannotAfford);
        }

        _armory.Add(item);
        return VillageResult.Ok;
    }

    /// <summary>Equips an armory item onto a unit at home and removes that item from the armory.</summary>
    public VillageResult TryEquip(Unit unit, Item item)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(item);
        if (!ReferenceEquals(Find(_home, unit.Id), unit))
        {
            return Find(_away, unit.Id) is not null
                ? Refuse(VillageRefusal.Away)
                : Refuse(VillageRefusal.NotOwned);
        }

        if (unit.Stats.HasBattleMaximum)
        {
            return Refuse(VillageRefusal.BattleLocked);
        }

        if (!Owns(item))
        {
            return Refuse(VillageRefusal.NotOwned);
        }

        if (SlotTaken(unit, item))
        {
            return Refuse(VillageRefusal.SlotTaken);
        }

        unit.Equip(item);
        _armory.Remove(item);
        return VillageResult.Ok;
    }

    /// <summary>
    /// Sends the named units on campaign and returns them in the requested order.
    /// The caller places that force on a match. Generals appointed to those units march with them.
    /// </summary>
    public VillageResult TryMarch(IReadOnlyList<EntityId> unitIds, out IReadOnlyList<Unit>? force)
    {
        ArgumentNullException.ThrowIfNull(unitIds);
        force = null;
        if (unitIds.Count == 0)
        {
            return Refuse(VillageRefusal.EmptyMarch);
        }

        var seen = new HashSet<EntityId>();
        var chosen = new List<Unit>(unitIds.Count);
        foreach (EntityId unitId in unitIds)
        {
            if (!seen.Add(unitId))
            {
                return Refuse(VillageRefusal.Duplicate);
            }

            Unit? unit = Find(_home, unitId);
            if (unit is null)
            {
                return Find(_away, unitId) is not null
                    ? Refuse(VillageRefusal.Away)
                    : Refuse(VillageRefusal.NotOwned);
            }

            if (!unit.IsAlive)
            {
                return Refuse(VillageRefusal.Defeated);
            }

            if (unit.Stats.HasBattleMaximum)
            {
                return Refuse(VillageRefusal.BattleLocked);
            }

            chosen.Add(unit);
        }

        foreach (Unit unit in chosen)
        {
            _home.Remove(unit);
            _away.Add(unit);
        }

        force = chosen;
        return VillageResult.Ok;
    }

    /// <summary>
    /// Brings a marched unit home and releases the battle's fixed stats.
    /// A defeated unit is removed. Its general stays in the village, unassigned.
    /// A survivor keeps the health they were missing and keeps their general.
    /// Call this after the battle is finished with the unit, not while a match still has it placed.
    /// Passing <paramref name="battle"/> settles that battle's experience onto this village once.
    /// </summary>
    public VillageResult TryReturn(Unit unit, Match? battle = null)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (battle is not null)
        {
            SettleBattle(battle);
        }

        if (!ReferenceEquals(Find(_away, unit.Id), unit))
        {
            return Find(_home, unit.Id) is not null
                ? Refuse(VillageRefusal.NotAway)
                : Refuse(VillageRefusal.NotOwned);
        }

        Release(unit);
        _away.Remove(unit);
        if (!unit.IsAlive)
        {
            if (unit.General is not null)
            {
                unit.Relieve();
            }

            return VillageResult.Ok;
        }

        _home.Add(unit);
        return VillageResult.Ok;
    }

    /// <summary>
    /// Adds the experience this village's units and generals earned in <paramref name="battle"/> and spends it on the user's level.
    /// The same battle is settled only once. Settle before a defeated unit is removed, so its experience still counts.
    /// </summary>
    public void SettleBattle(Match battle)
    {
        ArgumentNullException.ThrowIfNull(battle);
        if (!_settledBattles.Add(battle))
        {
            return;
        }

        int unitExperience = 0;
        foreach (Unit unit in _home)
        {
            unitExperience = CreditUnit(battle, unit, unitExperience);
        }

        foreach (Unit unit in _away)
        {
            unitExperience = CreditUnit(battle, unit, unitExperience);
        }

        int generalExperience = 0;
        foreach (General general in _generals)
        {
            int earned = battle.GetGeneralExperience(general.Id);
            if (earned <= 0)
            {
                continue;
            }

            general.AddExperience(earned);
            generalExperience = RuleLimits.SaturatingAdd(generalExperience, earned);
        }

        GainExperience(unitExperience, generalExperience);
    }

    private static int CreditUnit(Match battle, Unit unit, int total)
    {
        int earned = battle.GetUnitExperience(unit.Id);
        if (earned <= 0)
        {
            return total;
        }

        unit.AddExperience(earned);
        return RuleLimits.SaturatingAdd(total, earned);
    }

    private General CreateGeneral(GeneralOffer offer)
    {
        return new General(_ids.Next(), offer.Name, OwnerId, offer.Mental, offer.Attributes, offer.Level);
    }

    private static void Release(Unit unit)
    {
        unit.ClearBattleStats();
        unit.Stats.RevertBattleHealth();
    }

    /// <summary>
    /// Points the next level of <paramref name="definition"/> spends.
    /// The opening headquarters level is already built and costs nothing. Each later level costs two.
    /// </summary>
    private static int PointsToRaise(StructureDefinition definition, VillageStructure? standing)
    {
        if (definition.Role == StructureRole.Headquarters && standing is null)
        {
            return 0;
        }

        return definition.ConstructionPoints;
    }

    /// <summary>True when every building other than the headquarters is standing at the headquarters level.</summary>
    private bool OthersMatchHeadquarters()
    {
        int headquartersLevel = FindStructure(Rules.Headquarters.Id)?.Level ?? 0;
        foreach (StructureDefinition structure in Rules.Structures)
        {
            if (structure.Role == StructureRole.Headquarters)
            {
                continue;
            }

            VillageStructure? standing = FindStructure(structure.Id);
            if (standing is null || standing.Level != headquartersLevel)
            {
                return false;
            }
        }

        return true;
    }

    private int CountOf(string unitTypeId)
    {
        string unitClass = Rules.ClassOf(unitTypeId);
        int count = 0;
        foreach (Unit unit in _home)
        {
            if (string.Equals(Rules.ClassOf(unit.UnitTypeId), unitClass, StringComparison.Ordinal))
            {
                count++;
            }
        }

        foreach (Unit unit in _away)
        {
            if (string.Equals(Rules.ClassOf(unit.UnitTypeId), unitClass, StringComparison.Ordinal))
            {
                count++;
            }
        }

        return count;
    }

    private bool IdInUse(EntityId id)
    {
        return Find(_home, id) is not null || Find(_away, id) is not null || OwnsGeneral(id);
    }

    private bool OwnsGeneral(EntityId id)
    {
        foreach (General general in _generals)
        {
            if (general.Id == id)
            {
                return true;
            }
        }

        return false;
    }

    private bool Owns(General general)
    {
        foreach (General owned in _generals)
        {
            if (ReferenceEquals(owned, general))
            {
                return true;
            }
        }

        return false;
    }

    private bool Owns(Item item)
    {
        foreach (Item owned in _armory)
        {
            if (ReferenceEquals(owned, item))
            {
                return true;
            }
        }

        return false;
    }

    private Unit? FindCommand(EntityId generalId)
    {
        foreach (Unit unit in _home)
        {
            if (unit.General is General general && general.Id == generalId)
            {
                return unit;
            }
        }

        foreach (Unit unit in _away)
        {
            if (unit.General is General general && general.Id == generalId)
            {
                return unit;
            }
        }

        return null;
    }

    private VillageStructure? FindStructure(string structureId)
    {
        foreach (VillageStructure structure in _structures)
        {
            if (string.Equals(structure.Id, structureId, StringComparison.Ordinal))
            {
                return structure;
            }
        }

        return null;
    }

    private static Unit? Find(List<Unit> units, EntityId id)
    {
        foreach (Unit unit in units)
        {
            if (unit.Id == id)
            {
                return unit;
            }
        }

        return null;
    }

    private static bool SlotTaken(Unit unit, Item item)
    {
        foreach (Item equipped in unit.Items)
        {
            if (equipped.Slot == item.Slot)
            {
                return true;
            }
        }

        return false;
    }

    private static VillageResult Refuse(VillageRefusal refusal)
    {
        return VillageResult.Refuse(refusal);
    }
}
