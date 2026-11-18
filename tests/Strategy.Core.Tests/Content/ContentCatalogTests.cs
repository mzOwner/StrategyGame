using Strategy.Core.Buildings;
using Strategy.Content;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Skills;
using Strategy.Core.Units;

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
        Assert.Equal(0, catalog.Rules.MinimumDamage);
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
        Assert.False(map.GetTile(HexCoord.FromOddR(8, 1)).Passable);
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

}
