using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Maps;

public class HexMapTests
{
    [Fact]
    public void Neighbors_AreTheSixAxialDirections()
    {
        var origin = new HexCoord(0, 0);
        HexCoord[] neighbors = origin.Neighbors().ToArray();

        Assert.Equal(
            [
                new HexCoord(1, 0),
                new HexCoord(1, -1),
                new HexCoord(0, -1),
                new HexCoord(-1, 0),
                new HexCoord(-1, 1),
                new HexCoord(0, 1)
            ],
            neighbors);
        Assert.DoesNotContain(new HexCoord(1, 1), neighbors);
        Assert.All(neighbors, neighbor => Assert.Equal(1, origin.DistanceTo(neighbor)));
    }

    [Fact]
    public void Distance_UsesCubeDistanceRatherThanSquareDiagonals()
    {
        var origin = new HexCoord(0, 0);
        var far = new HexCoord(2, 2);

        Assert.Equal(4, origin.DistanceTo(far));
        Assert.Equal(4, MovementRules.Distance(origin, far));
        Assert.NotEqual(Math.Max(Math.Abs(far.Q), Math.Abs(far.R)), origin.DistanceTo(far));
    }

    [Fact]
    public void OddR_RoundTripsEveryCellOfTheSampleRectangle()
    {
        for (int row = 0; row < 8; row++)
        {
            for (int column = 0; column < 12; column++)
            {
                HexCoord hex = HexCoord.FromOddR(column, row);
                (int backColumn, int backRow) = hex.ToOddR();
                Assert.Equal(column, backColumn);
                Assert.Equal(row, backRow);
            }
        }

        Assert.Equal(new HexCoord(-1, 2), HexCoord.FromOddR(0, 2));
    }

    [Fact]
    public void PointyLayout_RoundTripsCentersAndPicksTheContainingHex()
    {
        const float size = 10f;
        var origin = new HexCoord(0, 0);
        var east = new HexCoord(1, 0);
        var southeast = new HexCoord(0, 1);

        HexPoint originPoint = HexLayout.ToWorld(origin, size);
        HexPoint eastPoint = HexLayout.ToWorld(east, size);
        HexPoint southeastPoint = HexLayout.ToWorld(southeast, size);

        Assert.Equal(0f, originPoint.X, precision: 3);
        Assert.Equal(0f, originPoint.Y, precision: 3);
        Assert.Equal(10f * MathF.Sqrt(3f), eastPoint.X, precision: 3);
        Assert.Equal(0f, eastPoint.Y, precision: 3);
        Assert.Equal(5f * MathF.Sqrt(3f), southeastPoint.X, precision: 3);
        Assert.Equal(15f, southeastPoint.Y, precision: 3);
        Assert.Equal(origin, HexLayout.FromWorld(originPoint, size));
        Assert.Equal(east, HexLayout.FromWorld(eastPoint, size));
        Assert.Equal(southeast, HexLayout.FromWorld(southeastPoint, size));
        Assert.Equal(origin, HexLayout.FromWorld(Lerp(originPoint, eastPoint, 0.3f), size));
        Assert.Equal(east, HexLayout.FromWorld(Lerp(originPoint, eastPoint, 0.7f), size));
    }

    [Fact]
    public void Map_KeepsOnlyAuthoredNeighborsInsideItsRectangle()
    {
        GameMap map = Rectangle(2, 2);
        HexCoord corner = HexCoord.FromOddR(0, 0);

        Assert.Equal(4, map.Tiles.Count);
        Assert.Contains(HexCoord.FromOddR(1, 0), map.Neighbors(corner));
        Assert.Contains(HexCoord.FromOddR(0, 1), map.Neighbors(corner));
        Assert.DoesNotContain(corner.Neighbor(HexDirection.West), map.Neighbors(corner));
        Assert.False(map.Contains(new HexCoord(5, 5)));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.GetTile(new HexCoord(5, 5)));
        Assert.Throws<ArgumentException>(() => new GameMap("bad", "Bad", 2, 2, map.Tiles.Take(3).ToArray()));
    }

    [Fact]
    public void TryMoveUnit_PaysTerrainCostAndRefusesAPartialMove()
    {
        GameMap map = Rectangle(2, 1, (column, _) => column == 1 ? 2 : 1);
        Match match = new(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, map);
        Unit unit = CreateUnit(movement: 1);
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0)));

        Assert.False(match.TryMoveUnit(unit.Id, HexCoord.FromOddR(1, 0)));

        Assert.Equal(HexCoord.FromOddR(0, 0), unit.Position);
        Assert.Equal(unit.Id, map.GetTile(HexCoord.FromOddR(0, 0)).Occupant);
        Assert.Null(map.GetTile(HexCoord.FromOddR(1, 0)).Occupant);
    }

    [Fact]
    public void TryMoveUnit_WalksAroundAnOccupiedHexWhenTheBudgetAllowsIt()
    {
        GameMap map = Rectangle(3, 2);
        Match match = new(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, map);
        Unit mover = CreateUnit(id: 1, movement: 3);
        Unit blocker = CreateUnit(id: 2, movement: 3);
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord blocked = HexCoord.FromOddR(1, 0);
        HexCoord goal = HexCoord.FromOddR(2, 0);
        Assert.True(match.TryPlaceUnit(mover, start));
        Assert.True(match.TryPlaceUnit(blocker, blocked));

        Assert.True(HexPathfinder.TryFindPath(map, start, goal, 3, Blocks(map, mover.Id), out IReadOnlyList<HexCoord> path));
        Assert.Equal([start, HexCoord.FromOddR(0, 1), HexCoord.FromOddR(1, 1), goal], path);
        Assert.False(HexPathfinder.TryFindPath(map, start, goal, 2, Blocks(map, mover.Id), out _));

        Assert.True(match.TryMoveUnit(mover.Id, goal));
        Assert.Equal(goal, mover.Position);
        Assert.Null(map.GetTile(start).Occupant);
        Assert.Equal(blocker.Id, map.GetTile(blocked).Occupant);
        Assert.Equal(mover.Id, map.GetTile(goal).Occupant);
    }

    [Fact]
    public void Ranges_UseHexDistanceForAttacksAndSkills()
    {
        GameMap map = Rectangle(3, 1);
        Match match = new(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, map);
        Unit unit = CreateUnit(range: 1);
        HexCoord origin = HexCoord.FromOddR(0, 0);
        Assert.True(match.TryPlaceUnit(unit, origin));
        var strike = new Skill("strike", "Strike", SkillTarget.SingleEnemy, 10, range: 1, cooldownTurns: 0, effect: null);
        var brace = new Skill("brace", "Brace", SkillTarget.Self, 0, range: 0, cooldownTurns: 3, effect: null);

        Assert.True(match.IsWithinAttackRange(unit.Id, origin));
        Assert.True(match.IsWithinAttackRange(unit.Id, HexCoord.FromOddR(1, 0)));
        Assert.False(match.IsWithinAttackRange(unit.Id, HexCoord.FromOddR(2, 0)));
        Assert.False(match.IsWithinAttackRange(unit.Id, new HexCoord(8, 8)));
        Assert.True(match.IsWithinSkillRange(unit.Id, strike, HexCoord.FromOddR(1, 0)));
        Assert.False(match.IsWithinSkillRange(unit.Id, strike, HexCoord.FromOddR(2, 0)));
        Assert.True(match.IsWithinSkillRange(unit.Id, brace, origin));
        Assert.False(match.IsWithinSkillRange(unit.Id, brace, HexCoord.FromOddR(1, 0)));
    }

    [Fact]
    public void Pathfinder_RefusesImpassableTerrainAndPrefersTheCheaperRoute()
    {
        GameMap map = Rectangle(
            3,
            2,
            (column, row) => column == 1 && row == 0 ? 5 : 1,
            (column, row) => !(column == 2 && row == 0));
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord costly = HexCoord.FromOddR(1, 0);
        HexCoord water = HexCoord.FromOddR(2, 0);
        HexCoord goal = HexCoord.FromOddR(1, 1);
        Func<HexCoord, bool> open = _ => false;

        Assert.False(map.GetTile(water).Passable);
        Assert.True(map.GetTile(costly).Passable);
        Assert.False(HexPathfinder.TryFindPath(map, start, water, movementPoints: 99, open, out _));
        Assert.True(HexPathfinder.TryFindPath(map, start, goal, movementPoints: 6, open, out IReadOnlyList<HexCoord> path));
        Assert.Equal([start, HexCoord.FromOddR(0, 1), goal], path);
        Assert.DoesNotContain(water, path);
        Assert.DoesNotContain(costly, path);
    }

    [Fact]
    public void FindReachable_StopsAtBudgetImpassableTilesAndOccupants()
    {
        GameMap map = Rectangle(3, 2, passable: (column, row) => !(column == 2 && row == 0));
        Match match = new(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, map);
        Unit mover = CreateUnit(id: 1, movement: 1);
        Unit blocker = CreateUnit(id: 2, movement: 3);
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord occupied = HexCoord.FromOddR(1, 0);
        HexCoord step = HexCoord.FromOddR(0, 1);
        HexCoord water = HexCoord.FromOddR(2, 0);
        HexCoord beyond = HexCoord.FromOddR(1, 1);
        Assert.True(match.TryPlaceUnit(mover, start));
        Assert.True(match.TryPlaceUnit(blocker, occupied));

        IReadOnlyList<HexCoord> reachable = match.GetReachableTiles(mover.Id);

        Assert.Equal([step], reachable);
        Assert.DoesNotContain(start, reachable);
        Assert.DoesNotContain(occupied, reachable);
        Assert.DoesNotContain(water, reachable);
        Assert.DoesNotContain(beyond, reachable);
        Assert.False(match.TryMoveUnit(mover.Id, occupied));
        Assert.False(match.TryMoveUnit(mover.Id, water));
        Assert.False(match.TryMoveUnit(mover.Id, beyond));
        Assert.Equal(start, mover.Position);
        Assert.Equal(blocker.Id, map.GetTile(occupied).Occupant);
    }

    [Fact]
    public void TryMoveUnit_SpendsMovementUntilTheOwnersNextTurn()
    {
        GameMap map = Rectangle(3, 1);
        Match match = new(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, map);
        Unit mover = CreateUnit(movement: 1);
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord middle = HexCoord.FromOddR(1, 0);
        HexCoord end = HexCoord.FromOddR(2, 0);
        Assert.True(match.TryPlaceUnit(mover, start));

        Assert.Equal(1, match.GetRemainingMovement(mover.Id));
        Assert.True(match.TryMoveUnit(mover.Id, middle));
        Assert.Equal(0, match.GetRemainingMovement(mover.Id));
        Assert.Empty(match.GetReachableTiles(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, end));
        Assert.Equal(middle, mover.Position);
        Assert.Equal(mover.Id, map.GetTile(middle).Occupant);

        for (int step = 0; step < 6; step++)
        {
            Assert.True(match.TryAdvancePhase());
        }

        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(1, match.GetRemainingMovement(mover.Id));
        Assert.True(match.TryMoveUnit(mover.Id, end));
        Assert.Equal(end, mover.Position);
    }

    private static HexPoint Lerp(HexPoint from, HexPoint to, float amount)
    {
        return new HexPoint(from.X + (to.X - from.X) * amount, from.Y + (to.Y - from.Y) * amount);
    }

    private static Func<HexCoord, bool> Blocks(GameMap map, EntityId moverId)
    {
        return hex =>
        {
            EntityId? occupant = map.GetTile(hex).Occupant;
            return occupant is not null && occupant != moverId;
        };
    }

    private static GameMap Rectangle(
        int columns,
        int rows,
        Func<int, int, int>? cost = null,
        Func<int, int, bool>? passable = null)
        => TestMaps.Rectangle(columns, rows, cost: cost, passable: passable, id: "test", name: "Test");

    private static Unit CreateUnit(int id = 1, int movement = 3, int range = 1)
        => TestUnits.Create(id, health: 20, movement: movement, range: range);
}
