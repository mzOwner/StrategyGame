using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Sessions;
using Strategy.Core.Tests.Support;

namespace Strategy.Core.Tests.Sessions;

public class LeadRoutTests
{
    [Fact]
    public void FirstPlacedUnit_IsTheLeadAndItsHexIsTheBase()
    {
        Match match = TestMatches.Start(TestMaps.Row(TerrainType.Plain, TerrainType.Plain, TerrainType.Plain));
        var lead = TestUnits.Create(1, ownerId: 0);
        var other = TestUnits.Create(2, ownerId: 0);

        Assert.True(match.TryPlaceUnit(lead, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(other, HexCoord.FromOddR(2, 0)));

        Assert.True(match.IsLead(lead.Id));
        Assert.False(match.IsLead(other.Id));
        Assert.False(match.IsRouting(other.Id));
    }

    [Fact]
    public void FallenLead_CostsOneMoraleAndTheSideRetreatsUntilItGathers()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(6, 2));
        var lead = TestUnits.Create(1, health: 1, ownerId: 0);
        var ally = TestUnits.Create(2, attack: 1, defense: 0, movement: 4, ownerId: 0);
        var enemy = TestUnits.Create(3, attack: 30, defense: 0, ownerId: 1);
        HexCoord home = HexCoord.FromOddR(0, 0);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(10), BuildingKind.Base, 0), home));
        Assert.True(match.TryPlaceUnit(lead, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(5, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(0, 1)));

        Assert.True(match.TryAttack(enemy.Id, lead.Id, out _));
        Assert.Null(match.FindUnit(lead.Id));
        Assert.True(match.IsRouting(ally.Id));
        Assert.Equal(-1, match.GetCombatPreview(ally.Id).Morale);
        Assert.Equal(HexCoord.FromOddR(2, 0), ally.Position);
        Assert.False(match.TryMoveUnit(ally.Id, HexCoord.FromOddR(1, 0)));
        Assert.False(match.TryAttack(ally.Id, enemy.Id, out _));

        TestMatches.Advance(match, 6);

        Assert.Null(match.FindUnit(ally.Id));
        Assert.Null(match.FindUnitAt(home));
        Assert.Equal(-1, match.GetCombatPreview(enemy.Id).Morale);
    }

    [Fact]
    public void WithdrawnSide_CostsEveryOtherPlayerOneMoraleStepForTwoRounds()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(6, 2), players: 3, maxTurns: 8);
        var lead = TestUnits.Create(1, health: 1, ownerId: 0);
        var ally = TestUnits.Create(2, ownerId: 0);
        var enemy = TestUnits.Create(3, attack: 30, defense: 0, ownerId: 1);
        var reserve = TestUnits.Create(4, ownerId: 1);
        var third = TestUnits.Create(5, ownerId: 2);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(10), BuildingKind.Base, 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(lead, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceUnit(reserve, HexCoord.FromOddR(5, 0)));
        Assert.True(match.TryPlaceUnit(third, HexCoord.FromOddR(5, 1)));

        Assert.True(match.TryAttack(enemy.Id, lead.Id, out _));

        Assert.Null(match.FindUnit(lead.Id));
        Assert.Null(match.FindUnit(ally.Id));
        Assert.Equal(-1, match.GetCombatPreview(enemy.Id).Morale);
        Assert.Equal(-1, match.GetCombatPreview(reserve.Id).Morale);
        Assert.Equal(-1, match.GetCombatPreview(third.Id).Morale);

        TestMatches.Advance(match, 9);
        Assert.Equal(-1, match.GetCombatPreview(enemy.Id).Morale);
        Assert.Equal(-1, match.GetCombatPreview(third.Id).Morale);

        TestMatches.Advance(match, 9);
        Assert.Equal(0, match.GetCombatPreview(enemy.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(reserve.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(third.Id).Morale);
    }

    [Fact]
    public void DefeatedAlly_DoesNotRoutTheSide()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 2));
        var lead = TestUnits.Create(1, attack: 30, defense: 0, ownerId: 0);
        var ally = TestUnits.Create(2, health: 1, ownerId: 0);
        var enemy = TestUnits.Create(3, attack: 1, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(lead, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 1)));

        Assert.True(match.TryAttack(enemy.Id, ally.Id, out _));

        Assert.True(match.IsLead(lead.Id));
        Assert.False(match.IsRouting(lead.Id));
        Assert.Null(match.FindUnit(ally.Id));
        Assert.Equal(0, match.GetCombatPreview(lead.Id).Morale);
    }

    [Fact]
    public void Attack_IsNotBlockedByAMountainBetweenTheUnits()
    {
        GameMap map = TestMaps.Rectangle(
            3,
            1,
            terrain: (column, _) => column == 1 ? TerrainType.Mountain : TerrainType.Plain,
            passable: (column, _) => column != 1);
        Match match = TestMatches.Start(map);
        var attacker = TestUnits.Create(1, attack: 20, defense: 0, range: 2, ownerId: 0);
        var defender = TestUnits.Create(2, health: 40, attack: 1, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(2, 0)));

        int health = defender.Stats.Health;
        Assert.True(match.TryAttack(attacker.Id, defender.Id, out _));
        Assert.True(defender.Stats.Health < health);
    }
}
