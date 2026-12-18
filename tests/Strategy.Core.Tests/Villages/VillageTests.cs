using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Units;
using Strategy.Core.Villages;

namespace Strategy.Core.Tests.Villages;

public class VillageTests
{
    [Fact]
    public void NewVillage_StartsWithItsStockStructuresAndGeneral()
    {
        (Village village, _) = Open();

        Assert.Equal(0, village.OwnerId);
        Assert.Equal("Home", village.Name);
        Assert.Equal(1, village.Day);
        Assert.Equal(10, village.GetStock("diamond"));
        Assert.Equal(8, village.GetStock("food"));
        Assert.Equal(1, village.RosterCap);
        Assert.Equal(1, village.RoomFor("test"));
        Assert.Equal(0, village.RoomFor("archer"));
        Assert.Equal(1, village.GeneralCap);
        Assert.Equal(5, village.HitPoints);
        Assert.Equal(5, village.Level);
        Assert.Equal(5, village.ConstructionPoints);
        Assert.Equal(5, village.ConstructionSpent);
        Assert.Equal(0, village.ConstructionAvailable);
        Assert.Equal(0, village.RosterCount);
        Assert.Contains(village.Structures, structure => structure.Id == "farm" && structure.Level == 1);
        Assert.Contains(village.Structures, structure => structure.Id == "barracks");
        Assert.Contains(village.Structures, structure => structure.Id == "headquarters");
        Assert.Contains(village.Structures, structure => structure.Id == "command-hall");
        Assert.Contains(village.Structures, structure => structure.Id == "gate");
        General ada = Assert.Single(village.Generals);
        Assert.Equal("Ada", ada.Name);
        Assert.Equal(1, ada.Level);
        Assert.Equal(12, ada.Mental);
        Assert.Null(village.CommandOf(ada));
    }

    [Fact]
    public void Produce_AddsTheDaysYieldAndRaiseIncreasesIt()
    {
        (Village village, _) = Open();

        village.Produce();

        Assert.Equal(2, village.Day);
        Assert.Equal(13, village.GetStock("food"));
        Assert.Equal(14, village.GetStock("diamond"));

        village.RaiseLevel();
        Assert.Equal(1, village.ConstructionAvailable);
        Assert.Equal(VillageRefusal.NeedConstruction, village.TryRaise("headquarters").Refusal);
        village.RaiseLevel();
        Assert.Equal(2, village.ConstructionAvailable);
        Assert.True(village.TryRaise("headquarters").Accepted);
        Assert.Equal(0, village.ConstructionAvailable);
        Assert.Equal(2, village.Structures.Single(structure => structure.Id == "headquarters").Level);
        village.RaiseLevel();
        Assert.True(village.TryRaise("farm").Accepted);
        Assert.Equal(2, village.Structures[0].Level);
        Assert.Equal(10, village.GetStock("food"));
        Assert.Equal(14, village.GetStock("diamond"));

        village.Produce();

        Assert.Equal(3, village.Day);
        Assert.Equal(20, village.GetStock("food"));
        Assert.Equal(VillageRefusal.HeadquartersWaiting, village.TryRaise("headquarters").Refusal);
        Assert.Equal(18, village.GetStock("diamond"));

        village.RaiseLevel();
        Assert.True(village.TryRaise("gate").Accepted);
        Assert.Equal(10, village.HitPoints);
        Assert.Equal(19, village.GetStock("food"));
        Assert.Equal(18, village.GetStock("diamond"));
        Assert.Equal(VillageRefusal.Unknown, village.TryRaise("keep").Refusal);
    }

    [Fact]
    public void Recruit_FillsTheRosterAndDoesNotSpendFood()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit first = Recruit(ids);
        Unit second = Recruit(ids);

        Assert.True(village.TryRecruit(first).Accepted);
        Assert.Equal(8, village.GetStock("food"));
        Assert.Equal(VillageRefusal.RosterFull, village.TryRecruit(second).Refusal);
        Assert.Equal(8, village.GetStock("food"));
        Assert.DoesNotContain(second, village.UnitsAtHome);

        village.RaiseLevel();
        village.RaiseLevel();
        Assert.True(village.TryRaise("headquarters").Accepted);
        village.RaiseLevel();
        Assert.True(village.TryRaise("barracks").Accepted);
        Assert.Equal(2, village.RoomFor("test"));
        Assert.Equal(6, village.GetStock("food"));
        Assert.True(village.TryRecruit(second).Accepted);
        Assert.Equal(6, village.GetStock("food"));
        Assert.Contains(second, village.UnitsAtHome);

        (Village bare, EntityIdGenerator bareIds) = Open(standingBarracks: false);
        Assert.Equal(VillageRefusal.NeedStructure, bare.TryRecruit(Recruit(bareIds)).Refusal);
        Assert.Equal(8, bare.GetStock("food"));
    }

    [Fact]
    public void Recruit_WaitsForTheHouseLevelAndTheStartingRank()
    {
        (Village village, EntityIdGenerator ids) = Open(recruitLevel: 2, recruitRank: UnitRank.Regular);
        var early = new Unit(ids.Next(), "test", "Test", new UnitStats(40, 5, 1, 3, 1), 0, rank: UnitRank.Regular);

        Assert.Equal(VillageRefusal.NeedLevel, village.TryRecruit(early).Refusal);
        Assert.Empty(village.UnitsAtHome);

        village.RaiseLevel();
        village.RaiseLevel();
        Assert.True(village.TryRaise("headquarters").Accepted);
        village.RaiseLevel();
        Assert.True(village.TryRaise("barracks").Accepted);

        var recruit = new Unit(ids.Next(), "test", "Test", new UnitStats(40, 5, 1, 3, 1), 0);
        Assert.Equal(VillageRefusal.WrongRank, village.TryRecruit(recruit).Refusal);
        Assert.True(village.TryRecruit(early).Accepted);
        Unit joined = Assert.Single(village.UnitsAtHome);
        Assert.Equal(1, joined.Level);
        Assert.Equal(UnitRank.Regular, joined.Rank);
    }

    [Fact]
    public void Training_PaysTheFoodForThatLevel()
    {
        (Village village, _) = Open();
        General ada = village.Generals[0];

        int first = village.Rules.GeneralExperienceToAdvance(1);
        Assert.Equal(500, first);
        Assert.Equal(VillageRefusal.NeedExperience, village.TryTrain(ada).Refusal);
        Assert.Equal(8, village.GetStock("food"));
        Assert.Equal(1, ada.Level);

        ada.AddExperience(first - 1);
        Assert.Equal(VillageRefusal.NeedExperience, village.TryTrain(ada).Refusal);
        Assert.Equal(first - 1, ada.Experience);

        ada.AddExperience(1);
        Assert.True(village.TryTrain(ada).Accepted);
        Assert.Equal(7, village.GetStock("food"));
        Assert.Equal(2, ada.Level);
        Assert.Equal(first, ada.Experience);

        int second = village.Rules.GeneralExperienceToAdvance(2);
        ada.AddExperience(second - ada.Experience);
        Assert.True(village.TryTrain(ada).Accepted);
        Assert.Equal(6, village.GetStock("food"));
        Assert.Equal(3, ada.Level);
        Assert.Equal(second, ada.Experience);
        Assert.Equal(3, village.GeneralLevelCap);
        Assert.Equal(VillageRefusal.MaxLevel, village.TryTrain(ada).Refusal);
        Assert.Equal(6, village.GetStock("food"));
    }

    [Fact]
    public void Recruit_RequiresHeadquartersPopulation()
    {
        (Village village, EntityIdGenerator ids) = Open(populationPerLevel: 1, roomPerLevel: 2);
        Unit first = Recruit(ids);
        Unit second = Recruit(ids);

        Assert.Equal(1, village.PopulationCap);
        Assert.Equal(2, village.RoomFor("test"));
        Assert.True(village.TryRecruit(first).Accepted);
        Assert.Equal(1, village.Population);
        Assert.Equal(VillageRefusal.NeedPopulation, village.TryRecruit(second).Refusal);

        Assert.True(village.TryMarch([first.Id], out _).Accepted);
        first.ApplyDamage(first.Stats.Health);
        Assert.True(village.TryReturn(first).Accepted);
        Assert.Equal(0, village.Population);
        Assert.True(village.TryRecruit(second).Accepted);
    }

    [Fact]
    public void Experience_FromUnitsAndGeneralsRaisesTheUser()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit unit = Recruit(ids);
        Assert.True(village.TryRecruit(unit).Accepted);
        General ada = village.Generals[0];
        int level = village.Level;
        int cost = village.Rules.ExperienceToAdvance(level);
        Assert.True(cost > 1);

        unit.AddExperience(cost - 1);
        village.GainExperience(unit.Experience, generalExperience: 0);
        Assert.Equal(cost - 1, village.Experience);
        Assert.Equal(level, village.Level);

        ada.AddExperience(1);
        village.GainExperience(unitExperience: 0, ada.Experience);
        Assert.Equal(level + 1, village.Level);
        Assert.Equal(0, village.Experience);
        Assert.Equal(level + 1, village.ConstructionPoints);
    }

    [Fact]
    public void SettleBattle_RaisesTheUserFromTheFight()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit unit = TestUnits.Create(ids.Next().Value, attack: 30, ownerId: 0, level: 10);
        Assert.True(village.TryRecruit(unit).Accepted);
        General ada = village.Generals[0];
        Assert.True(village.TryAppoint(ada, unit).Accepted);
        Assert.True(village.TryMarch([unit.Id], out _).Accepted);

        Match battle = TestMatches.Start(TestMaps.Rectangle(2, 1));
        Unit enemy = TestUnits.Create(ids.Next().Value, health: 1, defense: 0, ownerId: 1, level: 10);
        Assert.True(battle.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0)));
        Assert.True(battle.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 0)));
        Assert.True(battle.TryAttack(unit.Id, enemy.Id, out _));

        int earned = battle.GetUnitExperience(unit.Id);
        int generalEarned = battle.GetGeneralExperience(ada.Id);
        Assert.True(earned > 0);
        int level = village.Level;
        int pool = earned + generalEarned;
        while (level < VillageLimits.MaxUserLevel && pool >= village.Rules.ExperienceToAdvance(level))
        {
            pool -= village.Rules.ExperienceToAdvance(level);
            level++;
        }

        Assert.True(village.TryReturn(unit, battle).Accepted);

        Assert.Equal(earned, unit.Experience);
        Assert.Equal(generalEarned, ada.Experience);
        Assert.Equal(level, village.Level);
        Assert.Equal(pool, village.Experience);
        Assert.Contains(unit, village.UnitsAtHome);

        village.SettleBattle(battle);
        Assert.Equal(earned, unit.Experience);
        Assert.Equal(pool, village.Experience);
    }

    [Fact]
    public void SkillLevel_StopsAtTheHallAndAThirdOfTheGeneral()
    {
        (Village village, _) = Open();
        General ada = village.Generals[0];
        var edict = new Skill("edict", "Edict", SkillTarget.SingleEnemy, 0, 1, 0, effect: null);

        Assert.Equal(3, village.GeneralLevelCap);
        Assert.Equal(0, village.SkillLevelCap(ada));
        Assert.Equal(VillageRefusal.MaxLevel, village.TryLearnSkill(ada, edict).Refusal);

        GrantTrainingExperience(village, ada);
        Assert.True(village.TryTrain(ada).Accepted);
        GrantTrainingExperience(village, ada);
        Assert.True(village.TryTrain(ada).Accepted);
        Assert.Equal(3, ada.Level);
        Assert.Equal(VillageRefusal.MaxLevel, village.TryTrain(ada).Refusal);
        Assert.Equal(1, village.SkillLevelCap(ada));
        Assert.Equal(10, village.GetStock("diamond"));
        Assert.True(village.TryLearnSkill(ada, edict).Accepted);
        Assert.Equal(1, ada.SkillLevelOf("edict"));
        Assert.Equal(5, village.GetStock("diamond"));
        Assert.Equal(VillageRefusal.MaxLevel, village.TryRaiseSkillLevel(ada, "edict").Refusal);
        Assert.Equal(5, village.GetStock("diamond"));

        village.RaiseLevel();
        village.RaiseLevel();
        Assert.True(village.TryRaise("headquarters").Accepted);
        Assert.Equal(3, village.GeneralLevelCap);
        village.RaiseLevel();
        Assert.True(village.TryRaise("command-hall").Accepted);
        Assert.Equal(6, village.GeneralLevelCap);
        GrantTrainingExperience(village, ada);
        Assert.True(village.TryTrain(ada).Accepted);
        GrantTrainingExperience(village, ada);
        Assert.True(village.TryTrain(ada).Accepted);
        GrantTrainingExperience(village, ada);
        Assert.True(village.TryTrain(ada).Accepted);
        Assert.Equal(6, ada.Level);
        Assert.Equal(2, village.SkillLevelCap(ada));
        Assert.Equal(VillageRefusal.CannotAfford, village.TryRaiseSkillLevel(ada, "edict").Refusal);
        Assert.Equal(1, ada.SkillLevelOf("edict"));
        village.Produce();
        village.Produce();
        Assert.True(village.TryRaiseSkillLevel(ada, "edict").Accepted);
        Assert.Equal(2, ada.SkillLevelOf("edict"));
        Assert.Equal(3, village.GetStock("diamond"));
        Assert.Equal(VillageRefusal.MaxLevel, village.TryRaiseSkillLevel(ada, "edict").Refusal);
        Assert.Equal(3, village.GetStock("diamond"));
    }

    [Fact]
    public void Recruit_RejectsAUnitTheVillageCannotTake()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit stranger = TestUnits.Create(ids.Next().Value, ownerId: 1);
        Unit dead = Recruit(ids);
        dead.ApplyDamage(dead.Stats.Health);
        var archer = new Unit(ids.Next(), "archer", "Archer", new UnitStats(20, 4, 1, 3, 1), 0);
        Unit commanded = Recruit(ids);
        var outsider = new General(ids.Next(), "Outsider", 0, 5);
        commanded.Appoint(outsider);
        Unit locked = Recruit(ids);
        Match match = TestMatches.Start(TestMaps.Rectangle(2, 1));
        Assert.True(match.TryPlaceUnit(locked, HexCoord.FromOddR(0, 0)));

        Assert.Equal(VillageRefusal.WrongOwner, village.TryRecruit(stranger).Refusal);
        Assert.Equal(VillageRefusal.Defeated, village.TryRecruit(dead).Refusal);
        Assert.Equal(VillageRefusal.Unknown, village.TryRecruit(archer).Refusal);
        Assert.Equal(VillageRefusal.AlreadyAppointed, village.TryRecruit(commanded).Refusal);
        Assert.Equal(VillageRefusal.BattleLocked, village.TryRecruit(locked).Refusal);
        Assert.Equal(8, village.GetStock("food"));
        Assert.Empty(village.UnitsAtHome);
    }

    [Fact]
    public void Generals_AreRecruitedAppointedTrainedAndRelieved()
    {
        (Village village, EntityIdGenerator ids) = Open();
        village.Produce();
        village.Produce();
        General ada = village.Generals[0];
        Unit first = Recruit(ids);
        Unit second = Recruit(ids);
        Assert.True(village.TryRecruit(first).Accepted);
        village.RaiseLevel();
        village.RaiseLevel();
        Assert.True(village.TryRaise("headquarters").Accepted);
        village.RaiseLevel();
        Assert.True(village.TryRaise("barracks").Accepted);
        Assert.True(village.TryRecruit(second).Accepted);
        var stranger = new General(new EntityId(50), "Stranger", 0, 4);

        Assert.Equal(VillageRefusal.NotOwned, village.TryAppoint(stranger, first).Refusal);
        Assert.Equal(VillageRefusal.NotOwned, village.TryTrain(stranger).Refusal);
        Assert.True(village.TryAppoint(ada, first).Accepted);
        Assert.Same(ada, first.General);
        Assert.Same(first, village.CommandOf(ada));
        Assert.Equal(VillageRefusal.AlreadyAppointed, village.TryAppoint(ada, second).Refusal);
        Assert.Null(second.General);

        GrantTrainingExperience(village, ada);
        Assert.True(village.TryTrain(ada).Accepted);
        Assert.Equal(2, ada.Level);
        Assert.Equal(18, village.GetStock("diamond"));

        Assert.True(village.TryRelieve(first).Accepted);
        Assert.Null(first.General);
        Assert.Null(village.CommandOf(ada));
        Assert.Equal(VillageRefusal.NotAppointed, village.TryRelieve(first).Refusal);
        Assert.True(village.TryAppoint(ada, second).Accepted);

        Assert.Equal(VillageRefusal.GeneralCap, village.TryRecruitGeneral("ada", out General? blocked).Refusal);
        Assert.Null(blocked);
        Assert.Equal(18, village.GetStock("diamond"));
        village.RaiseLevel();
        Assert.True(village.TryRaise("command-hall").Accepted);
        Assert.Equal(2, village.GeneralCap);
        Assert.True(village.TryRecruitGeneral("ada", out General? hired).Accepted);
        Assert.NotNull(hired);
        Assert.Equal(2, village.Generals.Count);
        Assert.Equal(18, village.GetStock("diamond"));
        Assert.Equal(VillageRefusal.GeneralCap, village.TryRecruitGeneral("ada", out General? extra).Refusal);
        Assert.Null(extra);
        Assert.Equal(18, village.GetStock("diamond"));

        (Village poor, _) = Open(generalCost: 100);
        poor.RaiseLevel();
        poor.RaiseLevel();
        Assert.True(poor.TryRaise("headquarters").Accepted);
        poor.RaiseLevel();
        Assert.True(poor.TryRaise("command-hall").Accepted);
        Assert.Equal(VillageRefusal.CannotAfford, poor.TryRecruitGeneral("ada", out _).Refusal);
        Assert.Single(poor.Generals);

        (Village camp, _) = Open(standingCommandHall: false);
        Assert.Equal(0, camp.GeneralCap);
        Assert.Equal(VillageRefusal.NeedStructure, camp.TryTrain(camp.Generals[0]).Refusal);
        Assert.Equal(10, camp.GetStock("diamond"));
        Assert.Equal(1, camp.Generals[0].Level);

        (Village veteran, _) = Open(generalLevel: RuleLimits.MaxLevel);
        Assert.Equal(VillageRefusal.MaxLevel, veteran.TryTrain(veteran.Generals[0]).Refusal);
        Assert.Equal(10, veteran.GetStock("diamond"));
        Assert.Equal(RuleLimits.MaxLevel, veteran.Generals[0].Level);
    }

    [Fact]
    public void Market_BuysStocksAndItems()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Assert.Equal(VillageRefusal.Unknown, village.TryBuyStock("food").Refusal);
        Assert.Equal(8, village.GetStock("food"));
        Assert.Equal(10, village.GetStock("diamond"));

        var blade = new Item("blade", "Blade", EquipmentSlot.Weapon, 1, 0);
        var shield = new Item("shield", "Shield", EquipmentSlot.Armor, 0, 1);
        Assert.Equal(VillageRefusal.Unknown, village.TryBuyItem(shield).Refusal);
        Assert.True(village.TryBuyItem(blade).Accepted);
        Assert.Equal(5, village.GetStock("food"));
        Assert.Contains(blade, village.Armory);

        Unit unit = Recruit(ids);
        Assert.True(village.TryRecruit(unit).Accepted);
        Assert.Equal(VillageRefusal.NotOwned, village.TryEquip(unit, shield).Refusal);
        Assert.True(village.TryEquip(unit, blade).Accepted);
        Assert.Empty(village.Armory);
        Assert.Equal(1, unit.AttackBonus);

        var second = new Item("blade", "Blade", EquipmentSlot.Weapon, 1, 0);
        Assert.True(village.TryBuyItem(second).Accepted);
        Assert.Equal(VillageRefusal.SlotTaken, village.TryEquip(unit, second).Refusal);
        Assert.Contains(second, village.Armory);
        Assert.Equal(10, village.GetStock("diamond"));
        Assert.Equal(VillageRefusal.CannotAfford, village.TryBuyItem(second).Refusal);
        Assert.Equal(2, village.GetStock("food"));
    }

    [Fact]
    public void March_FieldsAForceAndReturnLetsItFightAgain()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit unit = Recruit(ids);
        Assert.True(village.TryRecruit(unit).Accepted);
        General ada = village.Generals[0];
        Assert.True(village.TryAppoint(ada, unit).Accepted);

        Assert.True(village.TryMarch([unit.Id], out IReadOnlyList<Unit>? force).Accepted);

        Assert.NotNull(force);
        Assert.Same(unit, Assert.Single(force));
        Assert.Empty(village.UnitsAtHome);
        Assert.Contains(unit, village.UnitsAway);
        Assert.Equal(VillageRefusal.Away, village.TryTrain(ada).Refusal);
        Assert.Equal(1, ada.Level);
        Assert.Equal(10, village.GetStock("diamond"));
        var blade = new Item("blade", "Blade", EquipmentSlot.Weapon, 1, 0);
        Assert.True(village.TryBuyItem(blade).Accepted);
        Assert.Equal(VillageRefusal.Away, village.TryEquip(unit, blade).Refusal);
        Assert.Contains(blade, village.Armory);

        Match first = TestMatches.Start(TestMaps.Rectangle(2, 1));
        Assert.True(first.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0)));
        Assert.True(unit.Stats.HasBattleMaximum);

        Assert.True(village.TryReturn(unit).Accepted);

        Assert.False(unit.Stats.HasBattleMaximum);
        Assert.Contains(unit, village.UnitsAtHome);
        Assert.Empty(village.UnitsAway);
        Assert.Same(ada, unit.General);
        Match second = TestMatches.Start(TestMaps.Rectangle(2, 1));
        Assert.True(second.TryPlaceUnit(unit, HexCoord.FromOddR(1, 0)));
    }

    [Fact]
    public void Return_KeepsTheHealthASurvivorWasMissing()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit unit = Recruit(ids);
        Assert.True(village.TryRecruit(unit).Accepted);
        Assert.True(village.TryMarch([unit.Id], out _).Accepted);
        unit.ApplyDamage(5);

        Assert.True(village.TryReturn(unit).Accepted);

        Assert.Equal(35, unit.Stats.Health);
        Assert.Contains(unit, village.UnitsAtHome);
        Assert.Equal(VillageRefusal.NotAway, village.TryReturn(unit).Refusal);
    }

    [Fact]
    public void March_DropsADefeatedUnitAndKeepsTheGeneral()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit unit = Recruit(ids);
        Assert.True(village.TryRecruit(unit).Accepted);
        General ada = village.Generals[0];
        Assert.True(village.TryAppoint(ada, unit).Accepted);
        Assert.True(village.TryMarch([unit.Id], out _).Accepted);
        unit.ApplyDamage(unit.Stats.Health);

        Assert.True(village.TryReturn(unit).Accepted);

        Assert.Empty(village.UnitsAtHome);
        Assert.Empty(village.UnitsAway);
        Assert.Null(unit.General);
        Assert.Same(ada, Assert.Single(village.Generals));
        Assert.Null(village.CommandOf(ada));
        Unit next = Recruit(ids);
        Assert.True(village.TryRecruit(next).Accepted);
        Assert.True(village.TryAppoint(ada, next).Accepted);
    }

    [Fact]
    public void March_LeavesTheVillageUntouchedWhenTheOrderIsIllegal()
    {
        (Village village, EntityIdGenerator ids) = Open();
        Unit unit = Recruit(ids);
        Assert.True(village.TryRecruit(unit).Accepted);

        Assert.Equal(VillageRefusal.EmptyMarch, village.TryMarch([], out _).Refusal);
        Assert.Equal(VillageRefusal.Duplicate, village.TryMarch([unit.Id, unit.Id], out _).Refusal);
        Assert.Equal(VillageRefusal.NotOwned, village.TryMarch([unit.Id, new EntityId(90)], out IReadOnlyList<Unit>? force).Refusal);
        Assert.Null(force);
        Assert.Contains(unit, village.UnitsAtHome);
        Assert.Empty(village.UnitsAway);

        unit.ApplyDamage(unit.Stats.Health);
        Assert.Equal(VillageRefusal.Defeated, village.TryMarch([unit.Id], out _).Refusal);
        Assert.Contains(unit, village.UnitsAtHome);
    }

    [Fact]
    public void TwoVillages_KeepSeparateStock()
    {
        VillageRules rules = Rules();
        var ids = new EntityIdGenerator();
        var home = new Village(0, "Home", rules, ids, rules.StartingLevel);
        var other = new Village(1, "Other", rules, ids, rules.StartingLevel);
        Unit unit = TestUnits.Create(ids.Next().Value, ownerId: 0);

        Assert.True(home.TryRecruit(unit).Accepted);

        Assert.Equal(8, home.GetStock("food"));
        Assert.Equal(8, other.GetStock("food"));
        Assert.Empty(other.UnitsAtHome);
        Assert.NotSame(home.Generals[0], other.Generals[0]);
        Assert.Equal(1, other.Generals[0].OwnerId);
    }

    [Fact]
    public void Construction_FollowsTheUsersLevel()
    {
        (Village village, _) = Open(standingFarm: false, standingBarracks: false, standingCommandHall: false, standingGate: false, standingMine: false);

        Assert.Equal(1, village.Level);
        Assert.Equal(0, village.ConstructionSpent);
        Assert.Equal(1, village.ConstructionAvailable);
        Assert.Equal(2, village.Rules.Headquarters.ConstructionPoints);
        Assert.Equal(1, village.Rules.CommandHall.ConstructionPoints);
        Assert.True(village.TryRaise("farm").Accepted);
        Assert.Equal(1, Assert.Single(village.Structures, structure => structure.Id == "farm").Level);
        Assert.Equal(6, village.GetStock("food"));
        Assert.Equal(10, village.GetStock("diamond"));
        Assert.Equal(VillageRefusal.HeadquartersCap, village.TryRaise("farm").Refusal);
        Assert.Equal(6, village.GetStock("food"));

        Assert.Equal(VillageRefusal.HeadquartersWaiting, village.TryRaise("headquarters").Refusal);
        Assert.Equal(6, village.GetStock("food"));

        village.Produce();
        village.RaiseLevel();
        village.RaiseLevel();
        village.RaiseLevel();
        village.RaiseLevel();
        Assert.True(village.TryRaise("barracks").Accepted);
        Assert.True(village.TryRaise("gate").Accepted);
        Assert.True(village.TryRaise("command-hall").Accepted);
        Assert.True(village.TryRaise("mine").Accepted);
        village.RaiseLevel();
        Assert.Equal(VillageRefusal.NeedConstruction, village.TryRaise("headquarters").Refusal);
        Assert.Equal(1, village.Structures.Single(structure => structure.Id == "headquarters").Level);
        village.RaiseLevel();
        Assert.Equal(2, village.ConstructionAvailable);
        Assert.True(village.TryRaise("headquarters").Accepted);
        Assert.Equal(0, village.ConstructionAvailable);
        Assert.Equal(2, village.Structures.Single(structure => structure.Id == "headquarters").Level);
        village.RaiseLevel();
        Assert.True(village.TryRaise("farm").Accepted);
        Assert.Equal(2, village.Structures.Single(structure => structure.Id == "farm").Level);
        Assert.Throws<InvalidOperationException>(() => new Village(0, "Home", Rules(), new EntityIdGenerator()));
    }

    [Fact]
    public void Rules_RejectAVillageWithoutAHeadquartersAndAMarketThatSellsDiamond()
    {
        InvalidDataException missing = Assert.Throws<InvalidDataException>(() => Rules(defineHeadquarters: false));
        Assert.Contains("needs a headquarters", missing.Message, StringComparison.Ordinal);

        InvalidDataException diamond = Assert.Throws<InvalidDataException>(() => Rules(sellDiamond: true));
        Assert.Contains("cannot sell", diamond.Message, StringComparison.Ordinal);
    }

    private static (Village Home, EntityIdGenerator Ids) Open(
        int generalLevel = 1,
        int generalCost = 4,
        bool standingFarm = true,
        bool standingBarracks = true,
        bool standingHeadquarters = true,
        bool standingCommandHall = true,
        bool standingGate = true,
        bool standingMine = true,
        int populationPerLevel = 10,
        int roomPerLevel = 1,
        int recruitLevel = 1,
        UnitRank recruitRank = UnitRank.Recruit)
    {
        var ids = new EntityIdGenerator();
        VillageRules rules = Rules(
            generalLevel,
            generalCost,
            standingFarm,
            standingBarracks,
            standingHeadquarters,
            standingCommandHall: standingCommandHall,
            standingGate: standingGate,
            standingMine: standingMine,
            populationPerLevel: populationPerLevel,
            roomPerLevel: roomPerLevel,
            recruitLevel: recruitLevel,
            recruitRank: recruitRank);
        var village = new Village(0, "Home", rules, ids, rules.StartingLevel);
        return (village, ids);
    }

    private static void GrantTrainingExperience(Village village, General general)
    {
        int need = village.Rules.GeneralExperienceToAdvance(general.Level);
        if (general.Experience < need)
        {
            general.AddExperience(need - general.Experience);
        }
    }

    private static Unit Recruit(EntityIdGenerator ids)
    {
        return TestUnits.Create(ids.Next().Value);
    }

    private static VillageRules Rules(
        int generalLevel = 1,
        int generalCost = 4,
        bool standingFarm = true,
        bool standingBarracks = true,
        bool standingHeadquarters = true,
        bool defineHeadquarters = true,
        bool standingCommandHall = true,
        bool standingGate = true,
        bool standingMine = true,
        bool sellDiamond = false,
        int populationPerLevel = 10,
        int roomPerLevel = 1,
        int recruitLevel = 1,
        UnitRank recruitRank = UnitRank.Recruit)
    {
        var market = new List<MarketStock>();
        if (sellDiamond)
        {
            market.Add(new MarketStock("diamond", 1));
        }

        var structures = new List<StructureDefinition>
        {
            StructureDefinition.Produce("farm", "Farm", "food", 5, VillageLimits.MaxBuildingLevel, [new GoodCost("food", 2)]),
            StructureDefinition.Produce("mine", "Mine", "diamond", 4, VillageLimits.MaxBuildingLevel, [new GoodCost("food", 1)]),
            StructureDefinition.Recruit("barracks", "Barracks", "test", roomPerLevel, VillageLimits.MaxBuildingLevel, [new GoodCost("food", 1)]),
            StructureDefinition.Gate("gate", "Gate", 5, VillageLimits.MaxBuildingLevel, [new GoodCost("food", 1)]),
            StructureDefinition.CommandHall("command-hall", "Command Hall", 1, VillageLimits.MaxBuildingLevel, [new GoodCost("food", 1)])
        };
        if (defineHeadquarters)
        {
            structures.Add(StructureDefinition.Headquarters("headquarters", "Headquarters", populationPerLevel, VillageLimits.MaxBuildingLevel, [new GoodCost("food", 1)]));
        }

        var starting = new List<string>();
        int startingLevel = 0;
        if (standingFarm)
        {
            starting.Add("farm");
            startingLevel++;
        }

        if (standingMine)
        {
            starting.Add("mine");
            startingLevel++;
        }

        if (standingGate)
        {
            starting.Add("gate");
            startingLevel++;
        }

        if (standingBarracks)
        {
            starting.Add("barracks");
            startingLevel++;
        }

        if (standingCommandHall)
        {
            starting.Add("command-hall");
            startingLevel++;
        }

        if (standingHeadquarters && defineHeadquarters)
        {
            starting.Add("headquarters");
        }

        if (startingLevel < 1)
        {
            startingLevel = 1;
        }

        return new VillageRules(
            "diamond",
            "food",
            [
                new StockDefinition("diamond", "Diamond", StockKind.Special),
                new StockDefinition("food", "Food", StockKind.Resource)
            ],
            [new GoodCost("diamond", 10), new GoodCost("food", 8)],
            structures,
            starting,
            "ada",
            [new RecruitOffer("test", level: recruitLevel, rank: recruitRank)],
            [new GeneralOffer("ada", "Ada", 12, [new GoodCost("food", generalCost)], generalLevel)],
            [new GoodCost("food", 1)],
            market,
            [new MarketItem("blade", 3)],
            startingLevel,
            experiencePerLevel: 10);
    }
}
