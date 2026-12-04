using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Tests.Support;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Buildings;

public class BuildingTests
{
    [Fact]
    public void EachOwner_HasOneBaseAndNoUnitEntersABuilding()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 2));
        var home = new Building(new EntityId(1), BuildingKind.Base, 0);
        var tower = new Building(new EntityId(2), BuildingKind.Tower, 0);
        var wall = new Building(new EntityId(3), BuildingKind.Wall, 0);
        var supply = new Building(new EntityId(4), BuildingKind.Supply, 1);
        var secondBase = new Building(new EntityId(5), BuildingKind.Base, 0);
        Assert.True(match.TryPlaceBuilding(home, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceBuilding(tower, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceBuilding(wall, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceBuilding(supply, HexCoord.FromOddR(3, 0)));
        Assert.False(match.TryPlaceBuilding(secondBase, HexCoord.FromOddR(0, 1)));

        var ally = TestUnits.Create(6, movement: 4, ownerId: 0);
        var enemy = TestUnits.Create(7, movement: 4, ownerId: 1);
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 1)));

        Assert.DoesNotContain(wall.Position, match.GetReachableTiles(ally.Id));
        Assert.DoesNotContain(tower.Position, match.GetReachableTiles(ally.Id));
        Assert.DoesNotContain(supply.Position, match.GetReachableTiles(ally.Id));
        Assert.DoesNotContain(home.Position, match.GetReachableTiles(ally.Id));
        Assert.DoesNotContain(wall.Position, match.GetReachableTiles(enemy.Id));
        Assert.DoesNotContain(tower.Position, match.GetReachableTiles(enemy.Id));
        Assert.False(match.TryMoveUnit(ally.Id, tower.Position));
        Assert.False(match.TryMoveUnit(ally.Id, wall.Position));
        Assert.False(match.TryMoveUnit(enemy.Id, tower.Position));
        Assert.False(match.TryMoveUnit(enemy.Id, wall.Position));
        Assert.Equal(tower, match.FindBuildingAt(tower.Position));
    }

    [Fact]
    public void BuildingLevel_FollowsItsOwnersLevel()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(3, 1));
        var tower = new Building(new EntityId(1), BuildingKind.Tower, 0);
        var wall = new Building(new EntityId(2), BuildingKind.Wall, 0);
        var other = new Building(new EntityId(3), BuildingKind.Supply, 1);
        Assert.True(match.TryPlaceBuilding(tower, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceBuilding(wall, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceBuilding(other, HexCoord.FromOddR(2, 0)));

        Assert.Equal(1, match.GetLevel(0));
        Assert.Equal(1, match.GetBuildingLevel(tower));
        Assert.Equal(1, match.GetBuildingLevel(wall));

        match.SetLevel(0, 4);

        Assert.Equal(4, match.GetBuildingLevel(tower));
        Assert.Equal(4, match.GetBuildingLevel(wall));
        Assert.Equal(1, match.GetBuildingLevel(other));
    }

    [Fact]
    public void Tower_StrikesEveryEnemyInsideItsLevelAtTheOwnersTurnEnd()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 2));
        var tower = new Building(new EntityId(1), BuildingKind.Tower, 0);
        Assert.True(match.TryPlaceBuilding(tower, HexCoord.FromOddR(0, 0)));
        var near = TestUnits.Create(2, health: 20, defense: 0, ownerId: 1);
        var far = TestUnits.Create(3, health: 20, defense: 0, ownerId: 1);
        var ally = TestUnits.Create(4, health: 20, defense: 0, ownerId: 0);
        Assert.True(match.TryPlaceUnit(near, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(far, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));

        TestMatches.Advance(match, 3);

        Assert.Equal(19, near.Stats.Health);
        Assert.Equal(20, far.Stats.Health);
        Assert.Equal(20, ally.Stats.Health);

        match.SetLevel(0, 2);
        TestMatches.Advance(match, 6);

        Assert.Equal(17, near.Stats.Health);
        Assert.Equal(18, far.Stats.Health);
        Assert.Equal(20, ally.Stats.Health);
    }

    [Fact]
    public void DestroyingEnemySupply_GrantsOneMoraleStepToEveryLivingAlly()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 2), maxTurns: 8);
        var ownSupply = new Building(new EntityId(1), BuildingKind.Supply, 0);
        var enemySupply = new Building(new EntityId(2), BuildingKind.Supply, 1);
        var secondSupply = new Building(new EntityId(3), BuildingKind.Supply, 1);
        var tower = new Building(new EntityId(4), BuildingKind.Tower, 1);
        Assert.True(match.TryPlaceBuilding(ownSupply, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceBuilding(enemySupply, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceBuilding(secondSupply, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceBuilding(tower, HexCoord.FromOddR(1, 1)));

        Unit attacker = TestUnits.Create(5, range: 1);
        Unit ally = TestUnits.Create(6, range: 1);
        Unit enemy = TestUnits.Create(7, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(2, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(3, 0)));

        Assert.False(match.TryDestroyBuilding(attacker.Id, ownSupply.Id));
        Assert.False(match.TryDestroyBuilding(attacker.Id, secondSupply.Id));
        Assert.Equal(0, match.GetCombatPreview(attacker.Id).Morale);
        Assert.Equal(ownSupply, match.FindBuilding(ownSupply.Id));

        Assert.True(match.TryDestroyBuilding(attacker.Id, enemySupply.Id));

        Assert.Null(match.FindBuilding(enemySupply.Id));
        Assert.Null(match.FindBuildingAt(enemySupply.Position));
        Assert.Equal(1, match.GetCombatPreview(attacker.Id).Morale);
        Assert.Equal(1, match.GetCombatPreview(ally.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(enemy.Id).Morale);
        Assert.True(match.IsNormalActivationComplete(attacker.Id));
        Assert.False(match.HasAttackAction(attacker.Id));

        Assert.True(match.TryDestroyBuilding(ally.Id, secondSupply.Id));

        Assert.Null(match.FindBuilding(secondSupply.Id));
        Assert.Equal(2, match.GetCombatPreview(attacker.Id).Morale);
        Assert.Equal(2, match.GetCombatPreview(ally.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(enemy.Id).Morale);
        Assert.Equal(tower, match.FindBuilding(tower.Id));
        Assert.Equal(ownSupply, match.FindBuilding(ownSupply.Id));

        TestMatches.Advance(match, 6);
        Assert.Equal(2, match.GetCombatPreview(attacker.Id).Morale);

        TestMatches.Advance(match, 6);
        Assert.Equal(0, match.GetCombatPreview(attacker.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(ally.Id).Morale);
    }

    [Fact]
    public void DestroyingTowerOrWall_RemovesItAndDoesNotGrantMorale()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(3, 2));
        var tower = new Building(new EntityId(1), BuildingKind.Tower, 1);
        var wall = new Building(new EntityId(2), BuildingKind.Wall, 1);
        Assert.True(match.TryPlaceBuilding(tower, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceBuilding(wall, HexCoord.FromOddR(2, 0)));
        Unit attacker = TestUnits.Create(3, range: 1);
        Unit ally = TestUnits.Create(4, range: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(1, 1)));

        Assert.True(match.TryDestroyBuilding(attacker.Id, tower.Id));
        Assert.Null(match.FindBuilding(tower.Id));
        Assert.Equal(0, match.GetCombatPreview(attacker.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(ally.Id).Morale);

        Assert.True(match.TryDestroyBuilding(ally.Id, wall.Id));
        Assert.Null(match.FindBuilding(wall.Id));
        Assert.Equal(0, match.GetCombatPreview(ally.Id).Morale);
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void DestroyingEnemyBase_GrantsMoraleAndEndsTheBattleWhenNoBaseRemains()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 2), maxTurns: 8);
        var enemyBase = new Building(new EntityId(1), BuildingKind.Base, 1);
        var ownBase = new Building(new EntityId(2), BuildingKind.Base, 0);
        Assert.True(match.TryPlaceBuilding(enemyBase, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceBuilding(ownBase, HexCoord.FromOddR(0, 1)));
        Unit attacker = TestUnits.Create(3, range: 1);
        Unit ally = TestUnits.Create(4, range: 1);
        Unit enemy = TestUnits.Create(5, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(2, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(3, 0)));

        Assert.True(match.TryDestroyBuilding(attacker.Id, enemyBase.Id));

        Assert.Null(match.FindBuilding(enemyBase.Id));
        Assert.Equal(1, match.GetCombatPreview(attacker.Id).Morale);
        Assert.Equal(1, match.GetCombatPreview(ally.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(enemy.Id).Morale);
        Assert.False(match.IsComplete);
        Assert.Equal(ownBase, match.FindBuilding(ownBase.Id));

        Assert.True(match.TryDestroyBuilding(ally.Id, ownBase.Id) == false);
        Unit raider = TestUnits.Create(6, range: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(raider, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryDestroyBuilding(raider.Id, ownBase.Id));

        Assert.Null(match.FindBuilding(ownBase.Id));
        Assert.Equal(1, match.GetCombatPreview(raider.Id).Morale);
        Assert.Equal(1, match.GetCombatPreview(enemy.Id).Morale);
        Assert.True(match.IsComplete);
        Assert.False(match.TryAdvancePhase());
    }
}
