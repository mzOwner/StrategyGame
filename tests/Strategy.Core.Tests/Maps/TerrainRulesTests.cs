using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Maps;

public class TerrainRulesTests
{
    [Fact]
    public void Mountain_CostsMoreMovementThanAUnitCanSpend()
    {
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord mountain = HexCoord.FromOddR(1, 0);
        HexCoord beyond = HexCoord.FromOddR(2, 0);
        var map = new GameMap(
            "row",
            "Row",
            3,
            1,
            [
                new MapTile(start, TerrainType.Plain, 1, passable: true),
                new MapTile(mountain, TerrainType.Mountain, GameRules.TurnCap, passable: true),
                new MapTile(beyond, TerrainType.Plain, 1, passable: true)
            ]);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 5, defense: 1, movement: 5);

        Assert.True(map.GetTile(mountain).Passable);
        Assert.Equal(GameRules.TurnCap, map.GetTile(mountain).MovementCost);
        Assert.True(match.TryPlaceUnit(unit, start));
        Assert.False(HexPathfinder.TryFindPath(map, start, mountain, movementPoints: 998, _ => false, out _));
        Assert.False(HexPathfinder.TryFindPath(map, start, beyond, movementPoints: 998, _ => false, out _));
        Assert.True(HexPathfinder.TryFindPath(map, start, mountain, movementPoints: GameRules.TurnCap, _ => false, out _));
        Assert.DoesNotContain(mountain, match.GetReachableTiles(unit.Id));
        Assert.False(match.TryMoveUnit(unit.Id, mountain));
        Assert.Equal(start, unit.Position);
    }

    [Fact]
    public void Hill_AddsConfiguredOutgoingDamage()
    {
        GameMap map = Row(TerrainType.Hill, TerrainType.Plain);
        Match match = Battle(map);
        Unit attacker = CreateUnit(1, attack: 10, defense: 0);
        Unit defender = CreateUnit(2, attack: 1, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        CombatPreview preview = match.GetCombatPreview(attacker.Id);
        AttackResult result = match.ResolveAttack(attacker.Id, defender.Id);

        Assert.Equal(15, preview.Attack);
        Assert.Equal(0, preview.Block);
        Assert.Equal(15, result.Damage.IncomingDamage);
        Assert.Equal(15, result.Damage.FinalDamage);
        Assert.Equal(25, defender.Stats.Health);
    }

    [Fact]
    public void Forest_AddsConfiguredArmorAgainstIncomingDamage()
    {
        GameMap map = Row(TerrainType.Plain, TerrainType.Forest);
        Match match = Battle(map);
        Unit attacker = CreateUnit(1, attack: 20, defense: 0);
        Unit defender = CreateUnit(2, attack: 1, defense: 4, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        CombatPreview preview = match.GetCombatPreview(defender.Id);
        AttackResult result = match.ResolveAttack(attacker.Id, defender.Id);

        Assert.Equal(20, match.GetCombatPreview(attacker.Id).Attack);
        Assert.Equal(11, preview.Block);
        Assert.Equal(20, result.Damage.IncomingDamage);
        Assert.Equal(8, result.Damage.BlockedDamage);
        Assert.Equal(12, result.Damage.FinalDamage);
    }

    [Fact]
    public void Plain_LeavesCombatUnchanged()
    {
        GameMap map = Row(TerrainType.Plain);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 12, defense: 6);
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0)));

        CombatPreview preview = match.GetCombatPreview(unit.Id);
        var resolver = new CombatResolver(new EffectSystem(), new GameRules { MinimumDamage = 0 });

        Assert.Equal(resolver.GetAttackPower(unit), preview.Attack);
        Assert.Equal(resolver.GetBlockAmount(unit), preview.Block);
        Assert.Equal(0, preview.Evasion);
        Assert.Equal(0, preview.Accuracy);
        Assert.Equal(0, preview.Critical);
        Assert.Equal(0, preview.Morale);
        Assert.Equal(TerrainModifier.None, match.GetTerrainContext(unit.Id).Modifier);
    }

    [Fact]
    public void Water_RemovesAPercentageOfCombatStatsAndLeavesMoraleAlone()
    {
        GameMap map = Row(TerrainType.Water, TerrainType.Plain);
        Match match = Battle(map);
        Unit attacker = new(
            new EntityId(1),
            "test",
            "Test",
            new UnitStats(40, attack: 20, defense: 9, movement: 10, range: 1, accuracy: 100, evasion: 100, critical: 100),
            ownerId: 0);
        Unit defender = CreateUnit(2, attack: 1, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        CombatPreview preview = match.GetCombatPreview(attacker.Id);
        AttackResult result = match.ResolveAttack(attacker.Id, defender.Id);

        Assert.Equal(18, preview.Attack);
        Assert.Equal(8, preview.Block);
        Assert.Equal(90, preview.Evasion);
        Assert.Equal(90, preview.Accuracy);
        Assert.Equal(90, preview.Critical);
        Assert.Equal(0, preview.Morale);
        Assert.Equal(0, match.GetTerrainContext(attacker.Id).Modifier.Damage);
        Assert.Equal(0, match.GetTerrainContext(attacker.Id).Modifier.Defense);
        Assert.Equal(10, match.GetTerrainContext(attacker.Id).Modifier.StatPenaltyPercent);
        Assert.Equal(0, match.GetTerrainContext(attacker.Id).Modifier.Morale);
        Assert.Equal(0, preview.Rage);
        Assert.Equal(20, attacker.Stats.Attack);
        Assert.Equal(100, attacker.Stats.Accuracy);
        Assert.True(result.Damage.FinalDamage is 18 or 30);
        Assert.Equal(40 - result.Damage.FinalDamage, defender.Stats.Health);
    }

    [Fact]
    public void Water_LimitsNonNavalMovementToTheConfiguredHexDistance()
    {
        GameMap map = Row(TerrainType.Water, TerrainType.Water, TerrainType.Water, TerrainType.Water);
        Match match = Battle(map);
        Unit swimmer = CreateUnit(1, attack: 5, defense: 1);
        HexCoord start = HexCoord.FromOddR(0, 0);
        Assert.True(match.TryPlaceUnit(swimmer, start));

        IReadOnlyList<HexCoord> reachable = match.GetReachableTiles(swimmer.Id);
        Assert.Contains(HexCoord.FromOddR(1, 0), reachable);
        Assert.Contains(HexCoord.FromOddR(2, 0), reachable);
        Assert.DoesNotContain(HexCoord.FromOddR(3, 0), reachable);
        Assert.False(match.TryMoveUnit(swimmer.Id, HexCoord.FromOddR(3, 0)));
        Assert.Equal(start, swimmer.Position);
        Assert.True(match.TryMoveUnit(swimmer.Id, HexCoord.FromOddR(2, 0)));
        Assert.Equal(HexCoord.FromOddR(2, 0), swimmer.Position);
        Assert.Equal(8, match.GetRemainingMovement(swimmer.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void LandToWater_StagesOnTheCoastThenEmbarksAndCanContinueOrReturn()
    {
        GameMap map = Row(TerrainType.Plain, TerrainType.Plain, TerrainType.Water, TerrainType.Water, TerrainType.Water);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 5, defense: 1, movement: 5);
        HexCoord inland = HexCoord.FromOddR(0, 0);
        HexCoord coast = HexCoord.FromOddR(1, 0);
        HexCoord water = HexCoord.FromOddR(2, 0);
        HexCoord further = HexCoord.FromOddR(3, 0);
        Assert.True(match.TryPlaceUnit(unit, inland));

        Assert.Contains(coast, match.GetReachableTiles(unit.Id));
        Assert.DoesNotContain(water, match.GetReachableTiles(unit.Id));
        Assert.False(match.TryPreviewPath(unit.Id, water, out _));
        Assert.False(match.TryMoveUnit(unit.Id, water));
        Assert.Equal(inland, unit.Position);
        Assert.Equal(TurnPhase.Start, match.Phase);

        Assert.True(match.TryMoveUnit(unit.Id, coast));
        Assert.Equal(coast, unit.Position);
        Assert.Equal(0, match.GetRemainingMovement(unit.Id));
        Assert.False(match.HasMovementAction(unit.Id));
        Assert.True(match.HasAttackAction(unit.Id));
        AssertTurnStayedWithMover(match);
        Assert.False(match.TryMoveUnit(unit.Id, water));
        Assert.Equal(coast, unit.Position);

        AdvanceToOwnersNextTurn(match);
        Assert.Equal(5, match.GetRemainingMovement(unit.Id));
        Assert.Contains(water, match.GetReachableTiles(unit.Id));
        Assert.DoesNotContain(further, match.GetReachableTiles(unit.Id));
        Assert.True(match.TryPreviewPath(unit.Id, water, out IReadOnlyList<HexCoord> embark));
        Assert.Equal([coast, water], embark);
        Assert.True(match.TryMoveUnit(unit.Id, water));
        Assert.Equal(water, unit.Position);
        Assert.Equal(0, match.GetRemainingMovement(unit.Id));
        Assert.True(match.HasAttackAction(unit.Id));
        AssertTurnStayedWithMover(match);

        AdvanceToOwnersNextTurn(match);
        Assert.Contains(further, match.GetReachableTiles(unit.Id));
        Assert.Contains(coast, match.GetReachableTiles(unit.Id));
        Assert.DoesNotContain(inland, match.GetReachableTiles(unit.Id));
        Assert.True(match.TryMoveUnit(unit.Id, coast));
        Assert.Equal(coast, unit.Position);
        Assert.Equal(0, match.GetRemainingMovement(unit.Id));
        AssertTurnStayedWithMover(match);
    }

    [Fact]
    public void WaterToLand_StagesOnCoastalWaterThenLandsAndCanContinueOrReturn()
    {
        GameMap map = Row(
            TerrainType.Plain,
            TerrainType.Plain,
            TerrainType.Water,
            TerrainType.Water,
            TerrainType.Water,
            TerrainType.Water);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 5, defense: 1, movement: 5);
        HexCoord inland = HexCoord.FromOddR(0, 0);
        HexCoord coast = HexCoord.FromOddR(1, 0);
        HexCoord shore = HexCoord.FromOddR(2, 0);
        HexCoord open = HexCoord.FromOddR(4, 0);
        HexCoord far = HexCoord.FromOddR(5, 0);
        Assert.True(match.TryPlaceUnit(unit, far));

        Assert.Contains(open, match.GetReachableTiles(unit.Id));
        Assert.DoesNotContain(shore, match.GetReachableTiles(unit.Id));
        Assert.DoesNotContain(coast, match.GetReachableTiles(unit.Id));
        Assert.True(match.TryMoveUnit(unit.Id, open));
        Assert.Equal(4, match.GetRemainingMovement(unit.Id));
        Assert.False(match.HasMovementAction(unit.Id));
        Assert.True(match.HasAttackAction(unit.Id));
        AssertTurnStayedWithMover(match);
        Assert.False(match.TryMoveUnit(unit.Id, shore));
        Assert.Equal(open, unit.Position);
        Assert.Equal(4, match.GetRemainingMovement(unit.Id));

        AdvanceToOwnersNextTurn(match);
        Assert.Equal(5, match.GetRemainingMovement(unit.Id));
        Assert.True(match.TryMoveUnit(unit.Id, shore));
        Assert.Equal(shore, unit.Position);
        Assert.Equal(0, match.GetRemainingMovement(unit.Id));
        Assert.True(match.HasAttackAction(unit.Id));
        AssertTurnStayedWithMover(match);
        Assert.False(match.TryMoveUnit(unit.Id, coast));

        AdvanceToOwnersNextTurn(match);
        Assert.Contains(coast, match.GetReachableTiles(unit.Id));
        Assert.DoesNotContain(inland, match.GetReachableTiles(unit.Id));
        Assert.False(match.TryPreviewPath(unit.Id, inland, out _));
        Assert.True(match.TryMoveUnit(unit.Id, coast));
        Assert.Equal(coast, unit.Position);
        Assert.Equal(0, match.GetRemainingMovement(unit.Id));
        AssertTurnStayedWithMover(match);

        AdvanceToOwnersNextTurn(match);
        Assert.Contains(inland, match.GetReachableTiles(unit.Id));
        Assert.Contains(shore, match.GetReachableTiles(unit.Id));
        Assert.True(match.TryMoveUnit(unit.Id, inland));
        Assert.Equal(inland, unit.Position);
        Assert.Equal(4, match.GetRemainingMovement(unit.Id));
        AssertTurnStayedWithMover(match);
    }

    [Fact]
    public void Naval_CrossesTheBoundaryWithoutStagingOrEndingTheTurn()
    {
        GameMap map = Row(TerrainType.Plain, TerrainType.Water, TerrainType.Plain);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 8, defense: 1);
        HexCoord land = HexCoord.FromOddR(0, 0);
        HexCoord otherLand = HexCoord.FromOddR(2, 0);
        Assert.True(match.TryPlaceUnit(unit, land, [Naval()]));

        Assert.Contains(otherLand, match.GetReachableTiles(unit.Id));
        Assert.True(match.TryMoveUnit(unit.Id, otherLand));
        Assert.Equal(otherLand, unit.Position);
        Assert.Equal(8, match.GetRemainingMovement(unit.Id));
        Assert.False(match.HasMovementAction(unit.Id));
        Assert.True(match.HasAttackAction(unit.Id));
        Assert.False(match.TryMoveUnit(unit.Id, land));
        Assert.Equal(otherLand, unit.Position);
        Assert.Equal(8, match.GetRemainingMovement(unit.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void OccupiedCoast_RejectsTheMoveWithoutSpendingOrEndingTheTurn()
    {
        GameMap map = Row(TerrainType.Plain, TerrainType.Plain, TerrainType.Water);
        Match match = Battle(map);
        Unit mover = CreateUnit(1, attack: 5, defense: 1, movement: 5);
        Unit blocker = CreateUnit(2, attack: 5, defense: 1);
        HexCoord inland = HexCoord.FromOddR(0, 0);
        HexCoord coast = HexCoord.FromOddR(1, 0);
        HexCoord water = HexCoord.FromOddR(2, 0);
        Assert.True(match.TryPlaceUnit(mover, inland));
        Assert.True(match.TryPlaceUnit(blocker, coast));

        Assert.DoesNotContain(coast, match.GetReachableTiles(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, coast));
        Assert.Equal(inland, mover.Position);
        Assert.Equal(blocker.Id, map.GetTile(coast).Occupant);
        Assert.Equal(5, match.GetRemainingMovement(mover.Id));
        Assert.Equal(TurnPhase.Start, match.Phase);

        GameMap shore = Row(TerrainType.Plain, TerrainType.Plain, TerrainType.Water);
        match = Battle(shore);
        mover = CreateUnit(3, attack: 5, defense: 1, movement: 5);
        blocker = CreateUnit(4, attack: 5, defense: 1);
        Assert.True(match.TryPlaceUnit(mover, coast));
        Assert.True(match.TryPlaceUnit(blocker, water));
        Assert.DoesNotContain(water, match.GetReachableTiles(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, water));
        Assert.Equal(coast, mover.Position);
        Assert.Equal(blocker.Id, shore.GetTile(water).Occupant);
        Assert.Equal(5, match.GetRemainingMovement(mover.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
    }

    [Fact]
    public void InvalidBoundaryPaths_AreRejectedByMovementAndPathPreview()
    {
        GameMap map = Row(TerrainType.Plain, TerrainType.Plain, TerrainType.Water, TerrainType.Water);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 5, defense: 1, movement: 5);
        HexCoord inland = HexCoord.FromOddR(0, 0);
        HexCoord coast = HexCoord.FromOddR(1, 0);
        HexCoord water = HexCoord.FromOddR(2, 0);
        HexCoord beyond = HexCoord.FromOddR(3, 0);
        Assert.True(match.TryPlaceUnit(unit, inland));

        Assert.False(match.TryPreviewPath(unit.Id, water, out _));
        Assert.False(match.TryPreviewPath(unit.Id, beyond, out _));
        Assert.False(match.TryMoveUnit(unit.Id, beyond));
        Assert.Equal(5, match.GetRemainingMovement(unit.Id));
        Assert.Equal(0, match.ActivePlayerIndex);

        Assert.True(match.TryMoveUnit(unit.Id, coast));
        AdvanceToOwnersNextTurn(match);
        Assert.False(match.TryPreviewPath(unit.Id, beyond, out _));
        Assert.False(match.TryMoveUnit(unit.Id, beyond));
        Assert.Equal(coast, unit.Position);
        Assert.Equal(5, match.GetRemainingMovement(unit.Id));
    }

    [Fact]
    public void Naval_GainsMoraleAndIgnoresTheWaterDistanceCap()
    {
        GameMap map = Row(TerrainType.Water, TerrainType.Plain, TerrainType.Plain, TerrainType.Plain);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 20, defense: 9);
        HexCoord start = HexCoord.FromOddR(0, 0);
        HexCoord far = HexCoord.FromOddR(3, 0);
        Assert.True(match.TryPlaceUnit(unit, start, [Naval()]));

        CombatPreview preview = match.GetCombatPreview(unit.Id);
        Assert.Equal(21, preview.Attack);
        Assert.Equal(10, preview.Block);
        Assert.Equal(1, preview.Evasion);
        Assert.Equal(1, preview.Accuracy);
        Assert.Equal(1, preview.Critical);
        Assert.Equal(6, preview.Morale);
        Assert.Contains(far, match.GetReachableTiles(unit.Id));
        Assert.True(match.TryMoveUnit(unit.Id, far));
        Assert.Equal(far, unit.Position);
        Assert.Equal(TerrainModifier.None, match.GetTerrainContext(unit.Id).Modifier);
    }

    [Fact]
    public void Moving_RemovesTheOldModifierAndAppliesTheNewHex()
    {
        GameMap map = Row(TerrainType.Hill, TerrainType.Plain, TerrainType.Forest);
        Match match = Battle(map);
        Unit unit = CreateUnit(1, attack: 10, defense: 4, movement: 5);
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0)));

        CombatPreview onHill = match.GetCombatPreview(unit.Id);
        Assert.Equal(15, onHill.Attack);
        Assert.Equal(4, onHill.Block);

        Assert.True(match.TryMoveUnit(unit.Id, HexCoord.FromOddR(1, 0)));
        CombatPreview onPlain = match.GetCombatPreview(unit.Id);
        Assert.Equal(10, onPlain.Attack);
        Assert.Equal(4, onPlain.Block);
        Assert.Equal(TerrainModifier.None, match.GetTerrainContext(unit.Id).Modifier);
        Assert.False(match.TryMoveUnit(unit.Id, HexCoord.FromOddR(2, 0)));
        Assert.Equal(HexCoord.FromOddR(1, 0), unit.Position);
        Assert.True(match.HasAttackAction(unit.Id));

        AdvanceToOwnersNextTurn(match);
        Assert.True(match.TryMoveUnit(unit.Id, HexCoord.FromOddR(2, 0)));
        CombatPreview inForest = match.GetCombatPreview(unit.Id);
        Assert.Equal(10, inForest.Attack);
        Assert.Equal(11, inForest.Block);
        Assert.Equal(HexCoord.FromOddR(2, 0), match.GetTerrainContext(unit.Id).Position);
    }

    [Fact]
    public void ResolveAttack_CombinesTerrainModifiersFromBothHexes()
    {
        GameMap map = Row(TerrainType.Hill, TerrainType.Forest);
        Match match = Battle(map);
        Unit attacker = CreateUnit(1, attack: 20, defense: 0);
        Unit defender = CreateUnit(2, attack: 1, defense: 4, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        AttackResult result = match.ResolveAttack(attacker.Id, defender.Id);

        Assert.Equal(24, result.Damage.IncomingDamage);
        Assert.Equal(8, result.Damage.BlockedDamage);
        Assert.Equal(16, result.Damage.FinalDamage);
        Assert.Equal(24, defender.Stats.Health);
    }

    private static void AssertTurnStayedWithMover(Match match)
    {
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    private static void AdvanceToOwnersNextTurn(Match match)
    {
        AssertTurnStayedWithMover(match);
        for (int step = 0; step < 6; step++)
        {
            Assert.True(match.TryAdvancePhase());
        }

        AssertTurnStayedWithMover(match);
    }

    private static Match Battle(GameMap map) => TestMatches.Start(map, terrain: TestTerrain.Library());

    private static TerrainLibrary Library() => TestTerrain.Library();

    private static GameMap Row(params TerrainType[] terrain) => TestMaps.Row(terrain);

    private static Unit CreateUnit(int id, int attack, int defense, int movement = 10, int ownerId = 0)
        => TestUnits.Create(id, attack: attack, defense: defense, movement: movement, ownerId: ownerId);

    private static EffectDefinition Naval() => TestTerrain.Naval();
}
