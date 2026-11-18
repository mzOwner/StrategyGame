using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Maps;

public class EnemyMovementCostTests
{
    [Fact]
    public void EntryCost_AddsTheSurchargeOnceWhenAnyEnemyIsAdjacent()
    {
        Match match = Battle(extra: 1, columns: 4);
        Unit mover = Unit(1, movement: 4);
        Unit enemy = Unit(2, ownerId: 1);
        Unit second = Unit(3, ownerId: 1);
        HexCoord open = HexCoord.FromOddR(0, 1);
        HexCoord threatened = HexCoord.FromOddR(2, 1);
        Assert.True(match.TryPlaceUnit(mover, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(3, 0)));
        Assert.True(match.TryPlaceUnit(second, HexCoord.FromOddR(3, 1)));

        Assert.Equal(1, match.GetEntryCost(mover.Id, open));
        Assert.Equal(2, match.GetEntryCost(mover.Id, threatened));
        Assert.Contains(threatened, match.GetReachableTiles(mover.Id));
        Assert.True(match.TryMoveUnit(mover.Id, threatened));
        Assert.Equal(2, match.GetRemainingMovement(mover.Id));
    }

    [Fact]
    public void EntryCost_IgnoresAlliesAndHexesAwayFromEnemies()
    {
        Match match = Battle(extra: 5);
        Unit mover = Unit(1, movement: 3);
        Unit ally = Unit(2);
        HexCoord besideAlly = HexCoord.FromOddR(1, 0);
        Assert.True(match.TryPlaceUnit(mover, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(2, 0)));

        Assert.Equal(1, match.GetEntryCost(mover.Id, besideAlly));
        Assert.True(match.TryMoveUnit(mover.Id, besideAlly));
        Assert.Equal(2, match.GetRemainingMovement(mover.Id));
    }

    [Fact]
    public void ReachableTiles_OmitAThreatenedHexTheBudgetCannotPay()
    {
        Match match = Battle(extra: 1);
        Unit mover = Unit(1, movement: 1);
        Unit enemy = Unit(2, ownerId: 1);
        HexCoord open = HexCoord.FromOddR(0, 1);
        HexCoord threatened = HexCoord.FromOddR(1, 0);
        Assert.True(match.TryPlaceUnit(mover, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));

        IReadOnlyList<HexCoord> reachable = match.GetReachableTiles(mover.Id);

        Assert.Contains(open, reachable);
        Assert.DoesNotContain(threatened, reachable);
        Assert.False(match.TryPreviewPath(mover.Id, threatened, out _));
        Assert.False(match.TryMoveUnit(mover.Id, threatened));
        Assert.Equal(HexCoord.FromOddR(0, 0), mover.Position);
        Assert.Equal(1, match.GetRemainingMovement(mover.Id));
    }

    private static Match Battle(int extra, int columns = 3)
    {
        var tiles = new List<MapTile>();
        for (int row = 0; row < 2; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(column, row), TerrainType.Plain, movementCost: 1));
            }
        }

        var rules = new GameRules
        {
            MaxPlayers = 2,
            MaxTurns = 4,
            EnemyAdjacentMovementCost = extra
        };
        return new Match(rules, new GameMap("threat", "Threat", columns, 2, tiles));
    }

    private static Unit Unit(int id, int movement = 3, int ownerId = 0)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(40, attack: 1, defense: 0, movement, range: 1),
            ownerId);
    }
}
