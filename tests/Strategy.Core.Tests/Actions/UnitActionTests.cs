using Strategy.Core.Combat;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Actions;

public class UnitActionTests
{
    [Fact]
    public void MoveThenAttack_KeepsTheTwoActionsIndependent()
    {
        GameMap map = Rectangle(2, 2);
        Match match = Battle(map);
        Unit attacker = CreateUnit(1, attack: 10, defense: 0, movement: 3);
        Unit defender = CreateUnit(2, attack: 1, defense: 0, movement: 3, ownerId: 1);
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord beside = HexCoord.FromOddR(0, 1);
        HexCoord enemy = HexCoord.FromOddR(1, 0);
        Assert.True(match.TryPlaceUnit(attacker, start));
        Assert.True(match.TryPlaceUnit(defender, enemy));

        Assert.True(match.TryMoveUnit(attacker.Id, beside));
        Assert.Equal(2, match.GetRemainingMovement(attacker.Id));
        Assert.False(match.HasMovementAction(attacker.Id));
        Assert.True(match.HasAttackAction(attacker.Id));
        Assert.Empty(match.GetReachableTiles(attacker.Id));
        Assert.False(match.TryPreviewPath(attacker.Id, start, out _));
        Assert.False(match.TryMoveUnit(attacker.Id, start));
        Assert.Equal(beside, attacker.Position);
        Assert.Equal(40, defender.Stats.Health);

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));
        Assert.Equal(10, result.Damage.FinalDamage);
        Assert.Equal(30, defender.Stats.Health);
        Assert.False(match.HasAttackAction(attacker.Id));
        Assert.Equal(2, match.GetRemainingMovement(attacker.Id));
        Assert.False(match.TryAttack(attacker.Id, defender.Id, out _));
        Assert.Equal(30, defender.Stats.Health);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void AttackThenMove_RejectsTheUnusedNormalMovement()
    {
        GameMap map = Rectangle(2, 2);
        Match match = Battle(map);
        Unit attacker = CreateUnit(1, attack: 8, defense: 0, movement: 3);
        Unit defender = CreateUnit(2, attack: 1, defense: 0, movement: 3, ownerId: 1);
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord beside = HexCoord.FromOddR(0, 1);
        HexCoord enemy = HexCoord.FromOddR(1, 0);
        Assert.True(match.TryPlaceUnit(attacker, start));
        Assert.True(match.TryPlaceUnit(defender, enemy));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));
        Assert.Equal(8, result.Damage.FinalDamage);
        Assert.Equal(32, defender.Stats.Health);
        Assert.False(match.HasAttackAction(attacker.Id));
        Assert.False(match.HasMovementAction(attacker.Id));
        Assert.True(match.IsNormalActivationComplete(attacker.Id));
        Assert.Equal(3, match.GetRemainingMovement(attacker.Id));
        Assert.False(match.TryAttack(attacker.Id, defender.Id, out _));
        Assert.Equal(32, defender.Stats.Health);

        Assert.False(match.TryMoveUnit(attacker.Id, beside));
        Assert.Equal(start, attacker.Position);
        Assert.Equal(3, match.GetRemainingMovement(attacker.Id));
        Assert.Empty(match.GetReachableTiles(attacker.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void DuplicateMovement_IsRejectedWhileTheAttackRemains()
    {
        GameMap map = Rectangle(3, 1);
        Match match = Battle(map);
        Unit mover = CreateUnit(1, attack: 4, defense: 0, movement: 5);
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord middle = HexCoord.FromOddR(1, 0);
        HexCoord end = HexCoord.FromOddR(2, 0);
        Assert.True(match.TryPlaceUnit(mover, start));

        Assert.True(match.TryMoveUnit(mover.Id, mover.Position));
        Assert.True(match.HasMovementAction(mover.Id));
        Assert.True(match.TryMoveUnit(mover.Id, middle));
        Assert.Equal(4, match.GetRemainingMovement(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.True(match.HasAttackAction(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, end));
        Assert.Equal(middle, mover.Position);
        Assert.Equal(mover.Id, map.GetTile(middle).Occupant);
        Assert.Null(map.GetTile(end).Occupant);
        Assert.Equal(4, match.GetRemainingMovement(mover.Id));
        Assert.True(match.TryMoveUnit(mover.Id, mover.Position));
    }

    [Fact]
    public void DuplicateAttack_IsRejectedWhileMovementRemains()
    {
        GameMap map = Rectangle(2, 1);
        Match match = Battle(map);
        Unit attacker = CreateUnit(1, attack: 6, defense: 0, movement: 4);
        Unit defender = CreateUnit(2, attack: 1, defense: 0, movement: 4, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out _));
        Assert.Equal(34, defender.Stats.Health);
        Assert.False(match.TryAttack(attacker.Id, defender.Id, out _));
        Assert.Equal(34, defender.Stats.Health);
        Assert.False(match.HasAttackAction(attacker.Id));
        Assert.False(match.HasMovementAction(attacker.Id));
        Assert.True(match.IsNormalActivationComplete(attacker.Id));
        Assert.Equal(4, match.GetRemainingMovement(attacker.Id));
        Assert.Equal(HexCoord.FromOddR(0, 0), attacker.Position);
    }

    [Fact]
    public void RejectedAttack_DoesNotSpendEitherAction()
    {
        GameMap map = Rectangle(3, 1);
        Match match = Battle(map);
        Unit attacker = CreateUnit(1, attack: 9, defense: 0, movement: 3);
        Unit defender = CreateUnit(2, attack: 1, defense: 0, movement: 3, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(2, 0)));

        Assert.False(match.TryAttack(attacker.Id, defender.Id, out _));
        Assert.False(match.TryAttack(attacker.Id, attacker.Id, out _));
        Assert.False(match.TryAttack(attacker.Id, new EntityId(99), out _));
        Assert.Equal(40, defender.Stats.Health);
        Assert.True(match.HasAttackAction(attacker.Id));
        Assert.True(match.HasMovementAction(attacker.Id));
        Assert.Equal(3, match.GetRemainingMovement(attacker.Id));

        Assert.True(match.TryMoveUnit(attacker.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));
        Assert.Equal(9, result.Damage.FinalDamage);
        Assert.Equal(31, defender.Stats.Health);
    }

    [Fact]
    public void Actions_ResetOnTheOwnersNextTurnAndLeaveTheOpponentSpent()
    {
        GameMap map = Rectangle(2, 2);
        Match match = Battle(map);
        Unit first = CreateUnit(1, attack: 5, defense: 0, movement: 3);
        Unit second = CreateUnit(2, attack: 5, defense: 0, movement: 3, ownerId: 1);
        Assert.True(match.TryPlaceUnit(first, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(second, HexCoord.FromOddR(0, 1)));

        Assert.True(match.TryMoveUnit(first.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryAttack(first.Id, second.Id, out _));
        Assert.False(match.HasMovementAction(first.Id));
        Assert.False(match.HasAttackAction(first.Id));

        Advance(match, 3);
        Assert.Equal(1, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.False(match.HasMovementAction(first.Id));
        Assert.False(match.HasAttackAction(first.Id));
        Assert.Equal(2, match.GetRemainingMovement(first.Id));
        Assert.True(match.HasMovementAction(second.Id));
        Assert.True(match.HasAttackAction(second.Id));
        Assert.Equal(3, match.GetRemainingMovement(second.Id));

        Assert.True(match.TryMoveUnit(second.Id, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryAttack(second.Id, first.Id, out _));
        Assert.Equal(2, match.GetRemainingMovement(second.Id));

        Advance(match, 3);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.True(match.HasMovementAction(first.Id));
        Assert.True(match.HasAttackAction(first.Id));
        Assert.Equal(3, match.GetRemainingMovement(first.Id));
        Assert.False(match.HasMovementAction(second.Id));
        Assert.False(match.HasAttackAction(second.Id));
        Assert.Equal(2, match.GetRemainingMovement(second.Id));
        Assert.True(match.TryMoveUnit(first.Id, HexCoord.FromOddR(0, 0)));

        Advance(match, 3);
        Assert.Equal(1, match.ActivePlayerIndex);
        Assert.True(match.HasMovementAction(second.Id));
        Assert.True(match.HasAttackAction(second.Id));
        Assert.Equal(3, match.GetRemainingMovement(second.Id));
        Assert.False(match.HasMovementAction(first.Id));
    }

    [Fact]
    public void WaterTransition_SpendsMovementButKeepsTheAttackAndThePlayerTurn()
    {
        GameMap map = Rectangle(3, 2, (column, row) => column == 2 && row == 0 ? TerrainType.Water : TerrainType.Plain);
        Match match = Battle(map);
        Unit mover = CreateUnit(1, attack: 7, defense: 0, movement: 4);
        Unit ally = CreateUnit(3, attack: 1, defense: 0, movement: 2);
        Unit enemy = CreateUnit(2, attack: 1, defense: 0, movement: 2, ownerId: 1);
        HexCoord coast = HexCoord.FromOddR(1, 0);
        HexCoord water = HexCoord.FromOddR(2, 0);
        HexCoord target = HexCoord.FromOddR(2, 1);
        HexCoord allyStart = HexCoord.FromOddR(0, 1);
        HexCoord allyStep = HexCoord.FromOddR(0, 0);
        Assert.True(match.TryPlaceUnit(mover, coast));
        Assert.True(match.TryPlaceUnit(ally, allyStart));
        Assert.True(match.TryPlaceUnit(enemy, target));

        Assert.True(match.TryMoveUnit(mover.Id, water));
        Assert.Equal(water, mover.Position);
        Assert.Equal(0, match.GetRemainingMovement(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.True(match.HasAttackAction(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, coast));
        Assert.Equal(water, mover.Position);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out AttackResult result));
        Assert.Equal(7, result.Damage.FinalDamage);
        Assert.Equal(33, enemy.Stats.Health);
        Assert.False(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.Equal(33, enemy.Stats.Health);
        Assert.Equal(0, match.GetRemainingMovement(mover.Id));

        Assert.True(match.HasMovementAction(ally.Id));
        Assert.True(match.TryMoveUnit(ally.Id, allyStep));
        Assert.Equal(allyStep, ally.Position);
        Assert.True(match.HasAttackAction(ally.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void EndingOneUnitsMovement_LeavesTheRestOfThePlayerTurnAvailable()
    {
        GameMap map = Rectangle(2, 2);
        Match match = Battle(map);
        Unit first = CreateUnit(1, attack: 4, defense: 0, movement: 3);
        Unit second = CreateUnit(2, attack: 4, defense: 0, movement: 3);
        HexCoord firstStart = HexCoord.FromOddR(0, 0);
        HexCoord firstStep = HexCoord.FromOddR(1, 0);
        HexCoord secondStart = HexCoord.FromOddR(0, 1);
        HexCoord secondStep = HexCoord.FromOddR(1, 1);
        Assert.True(match.TryPlaceUnit(first, firstStart));
        Assert.True(match.TryPlaceUnit(second, secondStart));

        Assert.True(match.TryMoveUnit(first.Id, firstStep));
        Assert.False(match.TryMoveUnit(first.Id, firstStart));
        Assert.True(match.HasAttackAction(first.Id));
        Assert.True(match.HasMovementAction(second.Id));
        Assert.True(match.HasAttackAction(second.Id));
        Assert.Contains(secondStep, match.GetReachableTiles(second.Id));

        Assert.True(match.TryMoveUnit(second.Id, secondStep));
        Assert.Equal(secondStep, second.Position);
        Assert.Equal(firstStep, first.Position);
        Assert.True(match.HasAttackAction(second.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.False(match.IsComplete);
    }

    private static void Advance(Match match, int phases) => TestMatches.Advance(match, phases);

    private static Match Battle(GameMap map) => TestMatches.Start(map);

    private static GameMap Rectangle(int columns, int rows, Func<int, int, TerrainType>? terrain = null)
        => TestMaps.Rectangle(columns, rows, terrain, id: "actions", name: "Actions");

    private static Unit CreateUnit(int id, int attack, int defense, int movement, int ownerId = 0)
        => TestUnits.Create(id, attack: attack, defense: defense, movement: movement, ownerId: ownerId);
}
