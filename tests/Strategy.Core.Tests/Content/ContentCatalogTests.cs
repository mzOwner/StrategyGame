using Strategy.Content;
using Strategy.Content.Catalog;
using Strategy.Content.Maps;
using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Units;
using Strategy.Core.Villages;

namespace Strategy.Core.Tests.Content;

public class ContentCatalogTests
{
    [Fact]
    public void Load_SampleData_BuildsRulesUnitsAndMap()
    {
        string dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");

        ContentCatalog catalog = ContentCatalog.Load(dataDirectory);
        Unit infantry = catalog.CreateUnit("heavy-infantry", new EntityId(1), ownerId: 0);
        GameMap map = catalog.CreateMap("open-plains");

        Assert.Equal(2, catalog.Rules.MaxPlayers);
        Assert.Equal(GameRules.TurnCap, catalog.Rules.MaxTurns);
        Assert.Equal(0, catalog.Rules.MinimumDamage);
        Assert.Equal(5, catalog.Rules.HealthRecoveryPercent);
        Assert.Equal(30, catalog.Rules.ActionWindowSeconds);
        Assert.Equal(20, catalog.Rules.EnemyAdjacentMovementCost);
        Assert.Equal(23, catalog.UnitTypeIds.Count);
        Assert.Equal("Heavy Infantry", infantry.Name);
        Assert.Equal(UnitClass.Infantry, infantry.Class);
        Assert.Equal(UnitClass.Archer, catalog.GetUnitClass("female-warriors"));
        Assert.Equal(UnitClass.Cavalry, catalog.GetUnitClass("secretary-cavalry"));
        Assert.Equal(UnitClass.Siege, catalog.GetUnitClass("dragon"));
        Assert.Equal(0, infantry.Stats.Mental);
        Assert.Equal(209, infantry.Stats.MaxHealth);
        Assert.Equal(16, infantry.Stats.Attack);
        Assert.Equal(34, infantry.Stats.Defense);
        Assert.Equal(52, infantry.Stats.Accuracy);
        Assert.Equal(15, infantry.Stats.Evasion);
        Assert.Equal(47, infantry.Stats.Critical);
        Assert.Equal(55, infantry.Stats.Movement);
        Assert.Equal(1, infantry.Stats.MinimumRange);
        Assert.Equal(1, infantry.Stats.Range);
        Assert.Equal(2.40m, catalog.Growth.Health);
        Assert.Equal(2.20m, catalog.Growth.Attack);
        Assert.Equal(2.10m, catalog.Growth.Defense);
        Assert.Equal(1.80m, catalog.Growth.Accuracy);
        Assert.Equal(1.80m, catalog.Growth.Evasion);
        Assert.Equal(1.90m, catalog.Growth.Critical);
        Assert.Equal(6, infantry.AttackBonus);
        Assert.Equal(3, infantry.DefenseBonus);
        Assert.Equal(3, infantry.Skills.Count);
        Assert.Equal(SkillKind.Active, catalog.GetSkill("strike").Kind);
        Assert.Equal(140, catalog.GetSkill("strike").AttackPercent);
        Assert.Equal(SkillKind.Passive, catalog.GetSkill("brace").Kind);
        Assert.Equal(SkillKind.Passive, catalog.GetSkill("aid").Kind);
        Assert.Empty(catalog.GetSkill("aid").Grants);
        Assert.Equal(2, catalog.GetSkill("brace").Effect!.DurationTurns);
        Assert.Equal(SkillTarget.SingleAlly, catalog.GetSkill("aid").Target);
        Assert.False(catalog.GetSkill("strike").PreventsCounterattack);
        Assert.False(catalog.GetSkill("strike").PreventsPassage);
        Assert.Equal(12, map.Width);
        Assert.Equal(8, map.Height);
        Assert.Equal(TerrainType.Hill, map.GetTile(HexCoord.FromOddR(9, 4)).Terrain);
        Assert.Equal(TerrainType.Water, map.GetTile(HexCoord.FromOddR(0, 7)).Terrain);
        Assert.True(map.GetTile(HexCoord.FromOddR(0, 7)).Passable);
        Assert.Equal(20, map.GetTile(HexCoord.FromOddR(0, 0)).MovementCost);
        Assert.Equal(20, map.GetTile(HexCoord.FromOddR(0, 7)).MovementCost);
        Assert.Equal(40, map.GetTile(HexCoord.FromOddR(2, 2)).MovementCost);
        Assert.Equal(40, map.GetTile(HexCoord.FromOddR(9, 4)).MovementCost);
        Assert.Equal(20, catalog.Terrain.Get(TerrainType.Plain).MovementCost);
        Assert.Equal(20, catalog.Terrain.Get(TerrainType.Water).MovementCost);
        Assert.Equal(40, catalog.Terrain.Get(TerrainType.Forest).MovementCost);
        Assert.Equal(40, catalog.Terrain.Get(TerrainType.Hill).MovementCost);
        Assert.Equal(TerrainType.Mountain, map.GetTile(HexCoord.FromOddR(8, 1)).Terrain);
        Assert.True(map.GetTile(HexCoord.FromOddR(8, 1)).Passable);
        Assert.Equal(GameRules.TurnCap, map.GetTile(HexCoord.FromOddR(8, 1)).MovementCost);
        Assert.Equal(GameRules.TurnCap, catalog.Terrain.Get(TerrainType.Mountain).MovementCost);
        Assert.Equal(GameRules.TurnCap, catalog.GetUnitEffects("heavy-infantry").Single(effect => effect.Id == "formation").DurationTurns);
        Assert.Equal(GameRules.TurnCap, catalog.GetUnitEffects("light-cavalry").Single(effect => effect.Id == "momentum").DurationTurns);
        Unit scout = catalog.CreateUnit("scout-infantry", new EntityId(2), ownerId: 0);
        Assert.Equal(73, scout.Stats.MaxHealth);
        Assert.Equal(30, scout.Stats.Attack);
        Assert.Equal(70, scout.Stats.Movement);
        Assert.Equal(1, scout.Stats.MinimumRange);
        Assert.Equal(1, scout.Stats.Range);
        Unit light = catalog.CreateUnit("light-infantry", new EntityId(3), ownerId: 0, level: 3);
        Assert.Equal(UnitRank.Recruit, light.Rank);
        Assert.Equal(208, light.Stats.MaxHealth);
        Assert.Equal(70, light.Stats.Movement);
        Unit forest = catalog.CreateUnit("forest-archers", new EntityId(4), ownerId: 0, level: 15);
        Unit naval = catalog.CreateUnit("naval-archers", new EntityId(5), ownerId: 0, level: 15);
        Assert.Equal(forest.Stats.MaxHealth, naval.Stats.MaxHealth);
        Assert.Equal(forest.Stats.Attack, naval.Stats.Attack);
        Assert.Equal(forest.Stats.Defense, naval.Stats.Defense);
        Assert.Equal(forest.Stats.Accuracy, naval.Stats.Accuracy);
        Assert.Equal(forest.Stats.Evasion, naval.Stats.Evasion);
        Assert.Equal(forest.Stats.Critical, naval.Stats.Critical);
        Assert.Equal(forest.Stats.Movement, naval.Stats.Movement);
        Assert.Equal(forest.Stats.MinimumRange, naval.Stats.MinimumRange);
        Assert.Equal(forest.Stats.Range, naval.Stats.Range);
        Assert.Contains("volley", catalog.GetUnitEffects("naval-archers").Select(effect => effect.Id));
        Assert.Contains("naval", catalog.GetUnitEffects("naval-archers").Select(effect => effect.Id));
        Assert.DoesNotContain("naval", catalog.GetUnitEffects("forest-archers").Select(effect => effect.Id));
        Assert.Contains("bombard", catalog.GetUnitEffects("dragon").Select(effect => effect.Id));
        Assert.Equal(TerrainType.Plain, map.GetTile(HexCoord.FromOddR(0, 0)).Terrain);
        Assert.True(map.GetTile(HexCoord.FromOddR(0, 0)).Passable);
        Assert.Equal(4, catalog.Terrain.Get(TerrainType.Hill).OccupiedModifier.OutgoingDamage);
        Assert.Equal(3, catalog.Terrain.Get(TerrainType.Forest).OccupiedModifier.Armor);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Water).OccupiedModifier.Damage);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Water).OccupiedModifier.Defense);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Water).OccupiedModifier.Accuracy);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Water).OccupiedModifier.Evasion);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Water).OccupiedModifier.Critical);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Water).OccupiedModifier.Morale);
        Assert.Equal(10, catalog.Terrain.Get(TerrainType.Water).OccupiedModifier.StatPenaltyPercent);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Water).NavalModifier.StatPenaltyPercent);
        Assert.Equal(2, catalog.Terrain.Get(TerrainType.Water).NavalModifier.Morale);
        Assert.Equal(2, catalog.Terrain.Get(TerrainType.Water).MaxHexDistance);
        Assert.Equal(0, catalog.Terrain.Get(TerrainType.Plain).OccupiedModifier.OutgoingDamage);
        Assert.Contains("formation", catalog.GetUnitEffects("heavy-infantry").Select(effect => effect.Id));
        Assert.Equal("diamond", catalog.VillageRules.SpecialId);
        Assert.Equal(StockKind.Special, catalog.VillageRules.FindStock("diamond")!.Kind);
        IReadOnlyList<UnitDeployment> deployments = catalog.GetDeployments("open-plains");
        Assert.Equal(3, deployments.Count);
        Assert.Equal(2, deployments.Count(deployment => deployment.OwnerId == 0));
        Assert.Contains(deployments, deployment => deployment.UnitTypeId == "light-cavalry" && deployment.OwnerId == 1);
        IReadOnlyList<BuildingPlacement> buildings = catalog.GetBuildings("open-plains");
        Assert.Equal(2, buildings.Count(building => building.Kind == BuildingKind.Base));
        Assert.Contains(buildings, building => building.Kind == BuildingKind.Tower && building.OwnerId == 0);
        Assert.Contains(buildings, building => building.Kind == BuildingKind.Wall && building.OwnerId == 0);
        Assert.Contains(buildings, building => building.Kind == BuildingKind.Supply && building.OwnerId == 1);
    }

    [Fact]
    public void Load_SampleData_GivesEachTypeItsAttackBand()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        (string Id, int Minimum, int Maximum)[] bands =
        [
            ("light-infantry", 1, 1),
            ("heavy-infantry", 1, 1),
            ("spear-infantry", 1, 1),
            ("axe-infantry", 1, 1),
            ("supply-infantry", 1, 1),
            ("scout-infantry", 1, 1),
            ("warrior", 1, 1),
            ("light-archers", 1, 2),
            ("forest-archers", 1, 2),
            ("naval-archers", 1, 2),
            ("crossbowman", 1, 3),
            ("cavalry-archers", 1, 2),
            ("female-warriors", 1, 2),
            ("light-cavalry", 1, 1),
            ("axe-cavalry", 1, 1),
            ("heavy-cavalry", 1, 1),
            ("spear-cavalry", 1, 1),
            ("tiger-cavalry", 1, 1),
            ("secretary-cavalry", 1, 1),
            ("ram", 1, 1),
            ("ballista", 2, 2),
            ("catapult", 2, 3),
            ("dragon", 2, 2)
        ];

        Assert.Equal(catalog.UnitTypeIds.Count, bands.Length);
        foreach ((string id, int minimum, int maximum) in bands)
        {
            Unit unit = catalog.CreateUnit(id, new EntityId(1), ownerId: 0);
            Assert.Equal(minimum, unit.Stats.MinimumRange);
            Assert.Equal(maximum, unit.Stats.Range);
        }

        Match match = OpenRow();
        Unit ballista = catalog.CreateUnit("ballista", new EntityId(1), ownerId: 0);
        Assert.True(match.TryPlaceUnit(ballista, HexCoord.FromOddR(0, 0)));
        Assert.False(match.IsWithinAttackRange(ballista.Id, HexCoord.FromOddR(0, 0)));
        Assert.False(match.IsWithinAttackRange(ballista.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.IsWithinAttackRange(ballista.Id, HexCoord.FromOddR(2, 0)));
        Assert.False(match.IsWithinAttackRange(ballista.Id, HexCoord.FromOddR(3, 0)));

        match = OpenRow();
        Unit catapult = catalog.CreateUnit("catapult", new EntityId(2), ownerId: 0);
        Assert.True(match.TryPlaceUnit(catapult, HexCoord.FromOddR(0, 0)));
        Assert.False(match.IsWithinAttackRange(catapult.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.IsWithinAttackRange(catapult.Id, HexCoord.FromOddR(2, 0)));
        Assert.True(match.IsWithinAttackRange(catapult.Id, HexCoord.FromOddR(3, 0)));
        Assert.False(match.IsWithinAttackRange(catapult.Id, HexCoord.FromOddR(4, 0)));

        match = OpenRow();
        Unit crossbow = catalog.CreateUnit("crossbowman", new EntityId(3), ownerId: 0);
        Assert.True(match.TryPlaceUnit(crossbow, HexCoord.FromOddR(0, 0)));
        Assert.False(match.IsWithinAttackRange(crossbow.Id, HexCoord.FromOddR(0, 0)));
        Assert.True(match.IsWithinAttackRange(crossbow.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.IsWithinAttackRange(crossbow.Id, HexCoord.FromOddR(3, 0)));
        Assert.False(match.IsWithinAttackRange(crossbow.Id, HexCoord.FromOddR(4, 0)));
    }

    [Fact]
    public void CreateUnit_AppliesTheSameRankPercentAtEveryLevel()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        Unit recruit = catalog.CreateUnit("light-infantry", new EntityId(1), ownerId: 0);
        Unit veteran = catalog.CreateUnit("light-infantry", new EntityId(2), ownerId: 0, rank: UnitRank.Veteran);
        Unit legend = catalog.CreateUnit("light-infantry", new EntityId(3), ownerId: 0, rank: UnitRank.Legend);
        Unit recruitAt15 = catalog.CreateUnit("light-infantry", new EntityId(4), ownerId: 0, level: 15);
        Unit veteranAt15 = catalog.CreateUnit("light-infantry", new EntityId(5), ownerId: 0, level: 15, rank: UnitRank.Veteran);
        Unit legendAt15 = catalog.CreateUnit("light-infantry", new EntityId(6), ownerId: 0, level: 15, rank: UnitRank.Legend);

        Assert.Equal(148, veteran.Stats.MaxHealth);
        Assert.Equal(32, veteran.Stats.Attack);
        Assert.Equal(30, veteran.Stats.Defense);
        Assert.Equal(57, veteran.Stats.Accuracy);
        Assert.Equal(35, veteran.Stats.Evasion);
        Assert.Equal(56, veteran.Stats.Critical);
        Assert.Equal(216, legend.Stats.MaxHealth);
        Assert.Equal(9656, veteranAt15.Stats.MaxHealth);
        Assert.Equal(14060, legendAt15.Stats.MaxHealth);
        Assert.Equal(UnitRanks.Apply(recruit.Stats.MaxHealth, UnitRank.Veteran), veteran.Stats.MaxHealth);
        Assert.Equal(UnitRanks.Apply(recruitAt15.Stats.Attack, UnitRank.Legend), legendAt15.Stats.Attack);
        Assert.Equal(recruit.Stats.Movement, veteran.Stats.Movement);
        Assert.Equal(recruit.Stats.Movement, legendAt15.Stats.Movement);
        Assert.Equal(recruit.Stats.MinimumRange, legend.Stats.MinimumRange);
        Assert.Equal(recruit.Stats.Range, legendAt15.Stats.Range);
        Assert.Equal(0, legend.Stats.Mental);
    }

    [Fact]
    public void Load_SampleData_SpendsMovementOnTileCosts()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        Assert.Equal(20, catalog.Terrain.Get(TerrainType.Plain).MovementCost);
        Assert.Equal(20, catalog.Terrain.Get(TerrainType.Water).MovementCost);
        Assert.Equal(40, catalog.Terrain.Get(TerrainType.Forest).MovementCost);
        Assert.Equal(40, catalog.Terrain.Get(TerrainType.Hill).MovementCost);

        foreach (string id in catalog.UnitTypeIds)
        {
            Unit at1 = catalog.CreateUnit(id, new EntityId(1), ownerId: 0);
            Unit at15 = catalog.CreateUnit(id, new EntityId(2), ownerId: 0, level: 15);
            Assert.InRange(at1.Stats.Movement, 55, 80);
            Assert.Equal(0, at1.Stats.Movement % 5);
            Assert.Equal(at1.Stats.Movement, at15.Stats.Movement);
            Assert.Equal(at1.Stats.MinimumRange, at15.Stats.MinimumRange);
            Assert.Equal(at1.Stats.Range, at15.Stats.Range);
        }

        Match plains = March(catalog, TerrainType.Plain, 5);
        Unit light = catalog.CreateUnit("light-infantry", new EntityId(1), ownerId: 0);
        Assert.Equal(70, light.Stats.Movement);
        Assert.True(plains.TryPlaceUnit(light, HexCoord.FromOddR(0, 0)));
        Assert.Equal(70, plains.GetRemainingMovement(light.Id));
        Assert.Equal(20, plains.GetEntryCost(light.Id, HexCoord.FromOddR(1, 0)));
        Assert.Contains(HexCoord.FromOddR(3, 0), plains.GetReachableTiles(light.Id));
        Assert.DoesNotContain(HexCoord.FromOddR(4, 0), plains.GetReachableTiles(light.Id));
        Assert.True(plains.TryMoveUnit(light.Id, HexCoord.FromOddR(3, 0)));
        Assert.Equal(10, plains.GetRemainingMovement(light.Id));

        Match forest = March(catalog, TerrainType.Forest, 3);
        Unit scout = catalog.CreateUnit("scout-infantry", new EntityId(2), ownerId: 0);
        Assert.Equal(70, scout.Stats.Movement);
        Assert.True(forest.TryPlaceUnit(scout, HexCoord.FromOddR(0, 0)));
        Assert.Equal(40, forest.GetEntryCost(scout.Id, HexCoord.FromOddR(1, 0)));
        Assert.Contains(HexCoord.FromOddR(1, 0), forest.GetReachableTiles(scout.Id));
        Assert.DoesNotContain(HexCoord.FromOddR(2, 0), forest.GetReachableTiles(scout.Id));
        Assert.True(forest.TryMoveUnit(scout.Id, HexCoord.FromOddR(1, 0)));
        Assert.Equal(30, forest.GetRemainingMovement(scout.Id));

        var threatened = new List<MapTile>
        {
            new(HexCoord.FromOddR(0, 0), TerrainType.Plain, 20),
            new(HexCoord.FromOddR(1, 0), TerrainType.Plain, 20),
            new(HexCoord.FromOddR(2, 0), TerrainType.Plain, 20)
        };
        Match beside = new(catalog.Rules, new GameMap("beside", "Beside", 3, 1, threatened), catalog.Terrain);
        Unit ram = catalog.CreateUnit("ram", new EntityId(3), ownerId: 0);
        Unit enemy = catalog.CreateUnit("heavy-infantry", new EntityId(4), ownerId: 1);
        Assert.Equal(55, ram.Stats.Movement);
        Assert.True(beside.TryPlaceUnit(ram, HexCoord.FromOddR(0, 0)));
        Assert.True(beside.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));
        Assert.Equal(40, beside.GetEntryCost(ram.Id, HexCoord.FromOddR(1, 0)));
        Assert.Contains(HexCoord.FromOddR(1, 0), beside.GetReachableTiles(ram.Id));
        Assert.True(beside.TryMoveUnit(ram.Id, HexCoord.FromOddR(1, 0)));
        Assert.Equal(15, beside.GetRemainingMovement(ram.Id));
    }

    [Fact]
    public void Load_SampleData_LetsNavalArchersCrossWater()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        Match forestMatch = March(catalog, TerrainType.Water, 5);
        Unit forest = catalog.CreateUnit("forest-archers", new EntityId(1), ownerId: 0);
        Assert.True(forestMatch.TryPlaceUnit(forest, HexCoord.FromOddR(0, 0), catalog.GetUnitEffects("forest-archers")));
        Assert.Contains(HexCoord.FromOddR(2, 0), forestMatch.GetReachableTiles(forest.Id));
        Assert.DoesNotContain(HexCoord.FromOddR(3, 0), forestMatch.GetReachableTiles(forest.Id));

        Match navalMatch = March(catalog, TerrainType.Water, 5);
        Unit naval = catalog.CreateUnit("naval-archers", new EntityId(2), ownerId: 0);
        Assert.True(navalMatch.TryPlaceUnit(naval, HexCoord.FromOddR(0, 0), catalog.GetUnitEffects("naval-archers")));
        Assert.Contains(HexCoord.FromOddR(3, 0), navalMatch.GetReachableTiles(naval.Id));
        Assert.DoesNotContain(HexCoord.FromOddR(4, 0), navalMatch.GetReachableTiles(naval.Id));
    }

    private static Match March(ContentCatalog catalog, TerrainType terrain, int columns)
    {
        int cost = catalog.Terrain.Get(terrain).MovementCost;
        var tiles = new List<MapTile>(columns);
        for (int column = 0; column < columns; column++)
        {
            tiles.Add(new MapTile(HexCoord.FromOddR(column, 0), terrain, cost));
        }

        return new Match(catalog.Rules, new GameMap("march", "March", columns, 1, tiles), catalog.Terrain);
    }

    private static Match OpenRow()
    {
        GameMap map = TestMaps.Row(
            TerrainType.Plain,
            TerrainType.Plain,
            TerrainType.Plain,
            TerrainType.Plain,
            TerrainType.Plain);
        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, map);
    }

    [Fact]
    public void Load_SampleData_OpensAVillageThatCanRecruitBuyAndAppoint()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        var ids = new EntityIdGenerator();
        Village village = catalog.CreateVillage(0, "Home", ids);

        Assert.Equal(1, village.Level);
        Assert.Equal(14, village.PopulationCap);
        Assert.Equal(1680, catalog.VillageRules.Headquarters.PopulationAt(15));
        Assert.Equal(100, catalog.VillageRules.ExperiencePerLevel);
        Assert.Equal(5, catalog.VillageRules.SkillDiamondCost(1));
        Assert.Equal(10, catalog.VillageRules.SkillDiamondCost(2));
        Assert.Equal(20, catalog.VillageRules.SkillDiamondCost(3));
        Assert.Equal(40, catalog.VillageRules.SkillDiamondCost(4));
        Assert.Equal(500, catalog.VillageRules.GeneralExperienceToAdvance(1));
        Assert.Equal(4500, catalog.VillageRules.GeneralExperienceToAdvance(5));
        Assert.Equal(211200, catalog.VillageRules.GeneralExperienceToAdvance(44));
        Assert.Equal(100, catalog.VillageRules.ExperienceToAdvance(1));
        Assert.Equal(1900, catalog.VillageRules.ExperienceToAdvance(10));
        StructureDefinition farm = catalog.VillageRules.FindStructure("farm")!;
        Assert.Equal(50, farm.YieldAt(1));
        Assert.Equal(200, farm.YieldAt(5));
        Assert.Equal(1300, farm.YieldAt(11));
        Assert.Equal(1700, farm.YieldAt(12));
        Assert.Equal(7000, farm.FoodAt(4));
        Assert.Equal(28000, farm.FoodAt(8));
        Assert.Equal(37000, farm.FoodAt(9));
        Assert.Equal(2100, catalog.VillageRules.FindStructure("gate")!.FoodAt(1));
        Assert.Equal(2900, catalog.VillageRules.Headquarters.FoodAt(1));
        Assert.Equal(177000, catalog.VillageRules.FindStructure("gate")!.FoodAt(15));
        Assert.Equal(202000, catalog.VillageRules.Headquarters.FoodAt(15));
        Assert.All(catalog.VillageRules.Structures, structure =>
        {
            Assert.InRange(structure.FoodAt(1), 2100, 2900);
            Assert.InRange(structure.FoodAt(15), 177000, 202000);
            for (int level = 2; level <= structure.MaxLevel; level++)
            {
                Assert.True(structure.FoodAt(level) > structure.FoodAt(level - 1));
            }
        });
        Assert.Equal(1400, catalog.VillageRules.TrainingPrice(5)[0].Amount);
        Assert.Equal(5700, catalog.VillageRules.TrainingPrice(9)[0].Amount);
        Assert.Equal(7800, catalog.VillageRules.TrainingPrice(10)[0].Amount);
        Assert.Equal(45, catalog.VillageRules.TrainingByLevel!.Count);
        Assert.Equal(51000, catalog.VillageRules.TrainingPrice(16)[0].Amount);
        Assert.Equal(106500000, catalog.VillageRules.TrainingPrice(45)[0].Amount);
        StructureDefinition mine = catalog.VillageRules.FindStructure("mine")!;
        Assert.Equal(4, mine.YieldAt(1));
        Assert.Equal(16, mine.YieldAt(5));
        Assert.Equal(260, mine.YieldAt(15));
        Assert.Equal(1000, catalog.VillageRules.FindStructure("gate")!.HitPointsAt(1));
        Assert.Equal(22000, catalog.VillageRules.FindStructure("gate")!.HitPointsAt(15));
        Assert.Equal(1, Assert.Single(village.Structures).Level);
        Assert.Equal("headquarters", Assert.Single(village.Structures).Id);
        Assert.Equal(0, village.ConstructionSpent);
        Assert.Equal(1, village.ConstructionAvailable);
        Assert.Equal(0, village.GeneralCap);
        Assert.Equal(2, catalog.VillageRules.Headquarters.ConstructionPoints);
        Assert.Equal(1, catalog.VillageRules.CommandHall.ConstructionPoints);
        Assert.Equal(StructureRole.CommandHall, catalog.VillageRules.CommandHall.Role);
        Assert.Equal("Captain", Assert.Single(village.Generals).Name);
        Assert.Equal("infantry", catalog.VillageRules.FindStructure("barracks")!.UnitTypeId);
        Assert.Equal("cavalry", catalog.VillageRules.FindStructure("stable")!.UnitTypeId);
        Assert.Equal("archer", catalog.VillageRules.FindStructure("archery")!.UnitTypeId);
        Assert.Equal("siege", catalog.VillageRules.FindStructure("siege-workshop")!.UnitTypeId);
        Assert.Equal("food", catalog.VillageRules.FindStructure("farm")!.GoodId);
        Assert.Equal("diamond", catalog.VillageRules.FindStructure("mine")!.GoodId);

        Assert.True(village.TryRaise("command-hall").Accepted);
        Assert.Equal(1, village.GeneralCap);

        village.RaiseLevel();
        Assert.True(village.TryRaise("barracks").Accepted);
        Assert.Equal(VillageRefusal.HeadquartersCap, village.TryRaise("barracks").Refusal);

        Unit infantry = catalog.CreateUnit("light-infantry", ids.Next(), 0);
        Assert.True(village.TryRecruit(infantry).Accepted);
        Assert.Equal(UnitRank.Recruit, infantry.Rank);
        Assert.Equal(VillageRefusal.NeedLevel, village.TryRecruit(catalog.CreateUnit("heavy-infantry", ids.Next(), 0, rank: UnitRank.Regular)).Refusal);
        Assert.Equal(VillageRefusal.RosterFull, village.TryRecruit(catalog.CreateUnit("light-infantry", ids.Next(), 0)).Refusal);
        Assert.True(village.TryAppoint(village.Generals[0], infantry).Accepted);

        village.RaiseLevel();
        Assert.True(village.TryRaise("mine").Accepted);
        int diamond = village.GetStock("diamond");
        village.Produce();
        Assert.Equal(diamond + 4, village.GetStock("diamond"));
    }

    [Fact]
    public void Load_SampleData_UnlocksEachUnitAtItsHouseLevelAndRank()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        (string Id, int Level, UnitRank Rank, int Population)[] recruits =
        [
            ("light-infantry", 1, UnitRank.Recruit, 56),
            ("heavy-infantry", 2, UnitRank.Regular, 68),
            ("spear-infantry", 4, UnitRank.Regular, 71),
            ("axe-infantry", 5, UnitRank.Regular, 74),
            ("supply-infantry", 6, UnitRank.Regular, 75),
            ("scout-infantry", 8, UnitRank.Veteran, 86),
            ("warrior", 10, UnitRank.Elite, 97),
            ("light-archers", 1, UnitRank.Recruit, 57),
            ("forest-archers", 3, UnitRank.Regular, 69),
            ("naval-archers", 5, UnitRank.Regular, 73),
            ("crossbowman", 7, UnitRank.Veteran, 84),
            ("cavalry-archers", 10, UnitRank.Elite, 98),
            ("female-warriors", 12, UnitRank.Elite, 101),
            ("light-cavalry", 1, UnitRank.Recruit, 58),
            ("axe-cavalry", 2, UnitRank.Recruit, 60),
            ("heavy-cavalry", 4, UnitRank.Regular, 72),
            ("spear-cavalry", 7, UnitRank.Veteran, 85),
            ("tiger-cavalry", 9, UnitRank.Elite, 96),
            ("secretary-cavalry", 11, UnitRank.Elite, 100),
            ("ram", 1, UnitRank.Recruit, 59),
            ("ballista", 3, UnitRank.Regular, 70),
            ("catapult", 9, UnitRank.Veteran, 87),
            ("dragon", 10, UnitRank.Elite, 99)
        ];

        Assert.Equal(recruits.Length, catalog.VillageRules.Recruits.Count);
        foreach ((string id, int level, UnitRank rank, int population) in recruits)
        {
            RecruitOffer? offer = catalog.VillageRules.FindRecruit(id);
            Assert.NotNull(offer);
            Assert.Equal(level, offer.Level);
            Assert.Equal(rank, offer.Rank);
            Assert.Equal(population, offer.Population);
            Assert.Equal(rank == UnitRank.Recruit ? 1 : 2, offer.PopulationAt(1, rank));
            Assert.Equal(population, offer.PopulationAt(15, rank));
        }

        RecruitOffer light = catalog.VillageRules.FindRecruit("light-infantry")!;
        Assert.Equal(1, light.PopulationAt(2, UnitRank.Recruit));
        Assert.Equal(68, light.PopulationAt(15, UnitRank.Legend));
        RecruitOffer female = catalog.VillageRules.FindRecruit("female-warriors")!;
        Assert.Equal(3, female.PopulationAt(2, UnitRank.Elite));
        Assert.Equal(101, female.PopulationAt(15, UnitRank.Elite));
    }

    [Fact]
    public void FinalRules_SpendTheUserGapAndKeepTheGeneralTotal()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        Village village = catalog.CreateVillage(0, "Home", new EntityIdGenerator());
        Assert.True(village.TryRaise("command-hall").Accepted);
        General captain = village.Generals[0];
        int food = village.GetStock("food");

        Assert.Equal(VillageRefusal.NeedExperience, village.TryTrain(captain).Refusal);
        Assert.Equal(food, village.GetStock("food"));

        captain.AddExperience(499);
        Assert.Equal(VillageRefusal.NeedExperience, village.TryTrain(captain).Refusal);

        captain.AddExperience(1);
        Assert.True(village.TryTrain(captain).Accepted);
        Assert.Equal(2, captain.Level);
        Assert.Equal(500, captain.Experience);
        Assert.Equal(food - 400, village.GetStock("food"));

        captain.AddExperience(700);
        Assert.True(village.TryTrain(captain).Accepted);
        Assert.Equal(3, captain.Level);
        Assert.Equal(1200, captain.Experience);
        Assert.Equal(food - 1000, village.GetStock("food"));

        village.GainExperience(99, 0);
        Assert.Equal(1, village.Level);
        Assert.Equal(99, village.Experience);
        village.GainExperience(1, 0);
        Assert.Equal(2, village.Level);
        Assert.Equal(0, village.Experience);
    }

    [Fact]
    public void Level121_RaisesTheHeadquartersTo13()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        Village village = catalog.CreateVillage(0, "Home", new EntityIdGenerator());
        string[] others = catalog.VillageRules.Structures
            .Where(structure => structure.Role != StructureRole.Headquarters)
            .Select(structure => structure.Id)
            .ToArray();

        for (int step = 0; step < 20000; step++)
        {
            if (village.TryRaise("headquarters").Accepted)
            {
                continue;
            }

            bool raised = false;
            foreach (string id in others)
            {
                if (village.TryRaise(id).Accepted)
                {
                    raised = true;
                    break;
                }
            }

            if (raised)
            {
                continue;
            }

            bool shortOfFood = village.TryRaise("headquarters").Refusal == VillageRefusal.CannotAfford
                || others.Any(id => village.TryRaise(id).Refusal == VillageRefusal.CannotAfford);
            if (shortOfFood && village.Structures.Any(structure => structure.Id == "farm"))
            {
                village.Produce();
                continue;
            }

            if (village.Level >= 121)
            {
                break;
            }

            village.RaiseLevel();
        }

        Assert.Equal(121, village.Level);
        int headquarters = village.Structures.Single(structure => structure.Id == "headquarters").Level;
        Assert.Equal(13, headquarters);
        Assert.Equal(VillageLimits.MaxBuildingLevel, catalog.VillageRules.Headquarters.MaxLevel);
        Assert.Equal(150, VillageLimits.MaxUserLevel);
        Assert.All(others, id => Assert.InRange(village.Structures.Single(structure => structure.Id == id).Level, 12, headquarters));
        Assert.Equal(0, village.ConstructionAvailable);
    }

    [Fact]
    public void TryLoad_RejectsAnOversizedJsonFile()
    {
        string root = Path.Combine(Path.GetTempPath(), "strategy-oversize-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllBytes(Path.Combine(root, "rules.json"), new byte[1_048_577]);
            bool loaded = ContentCatalog.TryLoad(root, out _, out string? error);

            Assert.False(loaded);
            Assert.Contains("too large", error, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
