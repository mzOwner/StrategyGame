using Strategy.Core.Buildings;
using Strategy.Content;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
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
        Unit infantry = catalog.CreateUnit("infantry", new EntityId(1), ownerId: 0);
        GameMap map = catalog.CreateMap("open-plains");

        Assert.Equal(2, catalog.Rules.MaxPlayers);
        Assert.Equal(GameRules.TurnCap, catalog.Rules.MaxTurns);
        Assert.Equal(0, catalog.Rules.MinimumDamage);
        Assert.Equal(5, catalog.Rules.HealthRecoveryPercent);
        Assert.Equal(30, catalog.Rules.ActionWindowSeconds);
        Assert.Equal(20, catalog.Rules.EnemyAdjacentMovementCost);
        Assert.Equal("Infantry", infantry.Name);
        Assert.Equal(0, infantry.Stats.Mental);
        Assert.Equal(0, infantry.Stats.Accuracy);
        Assert.Equal(0, infantry.Stats.Evasion);
        Assert.Equal(0, infantry.Stats.Critical);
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
        Assert.Equal(GameRules.TurnCap, catalog.GetUnitEffects("infantry").Single(effect => effect.Id == "formation").DurationTurns);
        Assert.Equal(GameRules.TurnCap, catalog.GetUnitEffects("cavalry").Single(effect => effect.Id == "momentum").DurationTurns);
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
        Assert.Contains("formation", catalog.GetUnitEffects("infantry").Select(effect => effect.Id));
        Assert.Equal("diamond", catalog.VillageRules.SpecialId);
        Assert.Equal(StockKind.Special, catalog.VillageRules.FindStock("diamond")!.Kind);
        IReadOnlyList<UnitDeployment> deployments = catalog.GetDeployments("open-plains");
        Assert.Equal(3, deployments.Count);
        Assert.Equal(2, deployments.Count(deployment => deployment.OwnerId == 0));
        Assert.Contains(deployments, deployment => deployment.UnitTypeId == "cavalry" && deployment.OwnerId == 1);
        IReadOnlyList<BuildingPlacement> buildings = catalog.GetBuildings("open-plains");
        Assert.Equal(2, buildings.Count(building => building.Kind == BuildingKind.Base));
        Assert.Contains(buildings, building => building.Kind == BuildingKind.Tower && building.OwnerId == 0);
        Assert.Contains(buildings, building => building.Kind == BuildingKind.Wall && building.OwnerId == 0);
        Assert.Contains(buildings, building => building.Kind == BuildingKind.Supply && building.OwnerId == 1);
    }

    [Fact]
    public void Load_SampleData_OpensAVillageThatCanRecruitBuyAndAppoint()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        var ids = new EntityIdGenerator();
        Village village = catalog.CreateVillage(0, "Home", ids);

        Assert.Equal(1, village.Level);
        Assert.Equal(1, village.PopulationCap);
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

        Unit infantry = catalog.CreateUnit("infantry", ids.Next(), 0);
        Assert.True(village.TryRecruit(infantry).Accepted);
        Assert.True(village.TryAppoint(village.Generals[0], infantry).Accepted);

        village.RaiseLevel();
        Assert.True(village.TryRaise("mine").Accepted);
        int diamond = village.GetStock("diamond");
        village.Produce();
        Assert.Equal(diamond + 4, village.GetStock("diamond"));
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
