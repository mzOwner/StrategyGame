using Strategy.Core.Buildings;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Sessions;

public class MatchTests
{
    [Fact]
    public void Constructor_StartsAtRoundOneWithoutProcessingEffects()
    {
        Unit unit = CreateUnit(1, health: 20);
        unit.ApplyDamage(8);
        Match match = CreateMatch();

        Assert.True(match.TryPlaceUnit(unit, new HexCoord(0, 0), [Regen(6)]));

        Assert.Equal(1, match.TurnNumber);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.False(match.IsComplete);
        Assert.Empty(OccupiedTiles(match).Except([new HexCoord(0, 0)]));
        Assert.Equal(12, unit.Stats.Health);
    }

    [Fact]
    public void TryPlaceUnit_SetsPositionAndOccupantTogether()
    {
        Match match = CreateMatch();
        Unit unit = CreateUnit(1);

        bool placed = match.TryPlaceUnit(unit, new HexCoord(2, 1));

        Assert.True(placed);
        Assert.Equal(new HexCoord(2, 1), unit.Position);
        Assert.Equal(unit.Id, match.Map.GetTile(new HexCoord(2, 1)).Occupant);
        Assert.Same(unit, match.FindUnitAt(new HexCoord(2, 1)));
        AssertConsistent(match);
    }

    [Fact]
    public void TryPlaceUnit_RejectsAnOccupiedOrInvalidTileWithoutChangingState()
    {
        Match match = CreateMatch();
        Unit first = CreateUnit(1);
        Unit second = CreateUnit(2);
        Unit outsider = CreateUnit(3);
        Assert.True(match.TryPlaceUnit(first, new HexCoord(0, 0)));

        Assert.False(match.TryPlaceUnit(second, new HexCoord(0, 0)));
        Assert.False(match.TryPlaceUnit(outsider, new HexCoord(8, 8)));
        Assert.False(match.TryPlaceUnit(first, new HexCoord(1, 1)));

        Assert.Equal(new HexCoord(0, 0), first.Position);
        Assert.Equal(new HexCoord(0, 0), second.Position);
        Assert.Null(match.Map.GetTile(new HexCoord(1, 1)).Occupant);
        Assert.Null(match.FindUnit(second.Id));
        Assert.Null(match.FindUnit(outsider.Id));
        AssertConsistent(match);
    }

    [Fact]
    public void TryMoveUnit_UpdatesBothTilesOrLeavesThemUntouched()
    {
        Match match = CreateMatch();
        Unit mover = CreateUnit(1);
        Unit blocker = CreateUnit(2);
        Assert.True(match.TryPlaceUnit(mover, new HexCoord(0, 0)));
        Assert.True(match.TryPlaceUnit(blocker, new HexCoord(1, 0)));

        Assert.True(match.TryMoveUnit(mover.Id, new HexCoord(0, 1)));
        Assert.Equal(new HexCoord(0, 1), mover.Position);
        Assert.Null(match.Map.GetTile(new HexCoord(0, 0)).Occupant);
        Assert.Equal(mover.Id, match.Map.GetTile(new HexCoord(0, 1)).Occupant);

        Assert.False(match.TryMoveUnit(mover.Id, new HexCoord(1, 0)));
        Assert.False(match.TryMoveUnit(mover.Id, new HexCoord(-1, 0)));
        Assert.False(match.TryMoveUnit(new EntityId(99), new HexCoord(2, 2)));
        Assert.True(match.TryMoveUnit(mover.Id, mover.Position));

        Assert.Equal(new HexCoord(0, 1), mover.Position);
        Assert.Equal(new HexCoord(1, 0), blocker.Position);
        Assert.Equal(blocker.Id, match.Map.GetTile(new HexCoord(1, 0)).Occupant);
        AssertConsistent(match);
    }

    [Fact]
    public void TryAdvancePhase_FollowsPlayerOrder()
    {
        Match match = CreateMatch(players: 2, maxTurns: 3);
        (int Player, TurnPhase Phase, int Round)[] expected =
        [
            (0, TurnPhase.Action, 1),
            (0, TurnPhase.End, 1),
            (1, TurnPhase.Start, 1),
            (1, TurnPhase.Action, 1),
            (1, TurnPhase.End, 1),
            (0, TurnPhase.Start, 2)
        ];

        foreach ((int player, TurnPhase phase, int round) in expected)
        {
            Assert.True(match.TryAdvancePhase());
            Assert.Equal(player, match.ActivePlayerIndex);
            Assert.Equal(phase, match.Phase);
            Assert.Equal(round, match.TurnNumber);
        }
    }

    [Fact]
    public void EndOfTurn_SkipsInitializationAndTicksOncePerPlayer()
    {
        Match match = CreateMatch(players: 2, maxTurns: 4);
        Unit first = CreateUnit(1, health: 40, ownerId: 0);
        Unit second = CreateUnit(2, health: 30, ownerId: 1);
        first.ApplyDamage(10);
        second.ApplyDamage(10);
        var pulse = new EffectDefinition(
            "pulse",
            "Pulse",
            EffectType.Regeneration,
            EffectTrigger.None,
            4,
            3,
            EffectScaling.None,
            ActivationTrigger.PlayerTurnEnd);
        Assert.True(match.TryPlaceUnit(first, new HexCoord(0, 0), [pulse]));
        Assert.True(match.TryPlaceUnit(second, new HexCoord(1, 0), [pulse]));
        Assert.Equal(30, first.Stats.Health);
        Assert.Equal(20, second.Stats.Health);

        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(TurnPhase.End, match.Phase);
        Assert.Equal(30, first.Stats.Health);
        Assert.Equal(20, second.Stats.Health);

        Assert.True(match.TryAdvancePhase());
        Assert.Equal(1, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.Equal(34, first.Stats.Health);
        Assert.Equal(24, second.Stats.Health);

        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(TurnPhase.End, match.Phase);
        Assert.Equal(34, first.Stats.Health);
        Assert.Equal(24, second.Stats.Health);

        Assert.True(match.TryAdvancePhase());
        Assert.Equal(38, first.Stats.Health);
        Assert.Equal(28, second.Stats.Health);
    }

    [Fact]
    public void Regeneration_TicksOnlyWhenThatOwnerEndsTheTurn()
    {
        Match match = CreateMatch(players: 2, maxTurns: 4);
        Unit first = CreateUnit(1, health: 40, ownerId: 0);
        Unit second = CreateUnit(2, health: 40, ownerId: 1);
        first.ApplyDamage(16);
        second.ApplyDamage(16);
        Assert.True(match.TryPlaceUnit(first, new HexCoord(0, 0), [Regen(5)]));
        Assert.True(match.TryPlaceUnit(second, new HexCoord(1, 0), [Regen(5)]));
        Assert.Equal(24, first.Stats.Health);
        Assert.Equal(24, second.Stats.Health);

        EndCurrentTurn(match);
        Assert.Equal(29, first.Stats.Health);
        Assert.Equal(24, second.Stats.Health);

        EndCurrentTurn(match);
        Assert.Equal(29, first.Stats.Health);
        Assert.Equal(29, second.Stats.Health);

        EndCurrentTurn(match);
        Assert.Equal(34, first.Stats.Health);
        Assert.Equal(29, second.Stats.Health);
    }

    [Fact]
    public void RegenerationDuration_StaysThroughOtherPlayersTurns()
    {
        Match match = CreateMatch(players: 2, maxTurns: 6);
        Unit unit = CreateUnit(1, health: 40, ownerId: 0);
        unit.ApplyDamage(20);
        Assert.True(match.TryPlaceUnit(unit, new HexCoord(0, 0), [Regen(5, duration: 2)]));

        EndCurrentTurn(match);
        Assert.Equal(25, unit.Stats.Health);

        EndCurrentTurn(match);
        Assert.Equal(25, unit.Stats.Health);

        EndCurrentTurn(match);
        Assert.Equal(30, unit.Stats.Health);

        EndCurrentTurn(match);
        EndCurrentTurn(match);
        Assert.Equal(30, unit.Stats.Health);
    }

    [Fact]
    public void HealthRecovery_HealsOnlyTheOwnersLivingUnitsWhenItsTurnEnds()
    {
        Match match = new(new GameRules { MaxPlayers = 2, MaxTurns = 6, HealthRecoveryPercent = 5 }, CreateMap(4, 4));
        Unit first = CreateUnit(1, health: 40, ownerId: 0);
        Unit heavy = CreateUnit(4, health: 100, ownerId: 0);
        Unit second = CreateUnit(2, health: 40, ownerId: 1);
        first.ApplyDamage(16);
        heavy.ApplyDamage(10);
        second.ApplyDamage(16);
        Assert.True(match.TryPlaceUnit(first, new HexCoord(0, 0)));
        Assert.True(match.TryPlaceUnit(heavy, new HexCoord(0, 1)));
        Assert.True(match.TryPlaceUnit(second, new HexCoord(1, 0)));

        EndCurrentTurn(match);
        Assert.Equal(26, first.Stats.Health);
        Assert.Equal(95, heavy.Stats.Health);
        Assert.Equal(24, second.Stats.Health);

        EndCurrentTurn(match);
        Assert.Equal(26, first.Stats.Health);
        Assert.Equal(95, heavy.Stats.Health);
        Assert.Equal(26, second.Stats.Health);

        first.Heal(13);
        EndCurrentTurn(match);
        Assert.Equal(40, first.Stats.Health);
    }

    [Fact]
    public void WipedSide_EndsTheBattleEvenWhenBasesRemain()
    {
        Match match = CreateMatch();
        var home = new Building(new EntityId(10), BuildingKind.Base, 0);
        var away = new Building(new EntityId(11), BuildingKind.Base, 1);
        Assert.True(match.TryPlaceBuilding(home, new HexCoord(0, 1)));
        Assert.True(match.TryPlaceBuilding(away, new HexCoord(3, 1)));
        Unit attacker = CreateUnit(1, health: 40, attack: 30, defense: 0);
        Unit ally = CreateUnit(2, health: 40, ownerId: 0);
        Unit enemy = CreateUnit(3, health: 10, attack: 1, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, new HexCoord(0, 0)));
        Assert.True(match.TryPlaceUnit(ally, new HexCoord(1, 1)));
        Assert.True(match.TryPlaceUnit(enemy, new HexCoord(1, 0)));

        Assert.False(match.IsComplete);
        Assert.True(match.TryAttack(attacker.Id, enemy.Id, out _));

        Assert.Null(match.FindUnit(enemy.Id));
        Assert.NotNull(match.FindUnit(ally.Id));
        Assert.True(match.IsComplete);
        Assert.Equal(0, match.Winner);
        Assert.False(match.TryAdvancePhase());
    }

    [Fact]
    public void TurnCap_AwardsTheSideWithGreaterFightingPower()
    {
        Match match = CreateMatch(maxTurns: 1);
        Unit strong = CreateUnit(1, health: 40, attack: 10, defense: 1, ownerId: 0);
        Unit weak = CreateUnit(2, health: 20, attack: 1, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(strong, new HexCoord(0, 0)));
        Assert.True(match.TryPlaceUnit(weak, new HexCoord(3, 0)));

        Assert.Equal(55, match.GetFightingPower(0));
        Assert.Equal(25, match.GetFightingPower(1));
        Assert.Null(match.Winner);

        for (int step = 0; step < 6; step++)
        {
            Assert.True(match.TryAdvancePhase());
        }

        Assert.True(match.IsComplete);
        Assert.Equal(0, match.Winner);
    }

    [Fact]
    public void FightingPower_CountsItemsAndOwnerLevel()
    {
        Match match = CreateMatch(maxTurns: 1);
        Unit plain = CreateUnit(1, health: 40, attack: 10, defense: 1, ownerId: 0);
        Unit armed = CreateUnit(2, health: 40, attack: 10, defense: 1, ownerId: 1);
        armed.Equip(new Item("sword", "Sword", EquipmentSlot.Weapon, attackBonus: 6, defenseBonus: 0));
        Assert.True(match.TryPlaceUnit(plain, new HexCoord(0, 0)));
        Assert.True(match.TryPlaceUnit(armed, new HexCoord(3, 0)));

        Assert.Equal(55, match.GetFightingPower(0));
        Assert.Equal(61, match.GetFightingPower(1));

        match.SetLevel(1, 2);
        Assert.Equal(122, match.GetFightingPower(1));

        for (int step = 0; step < 6; step++)
        {
            Assert.True(match.TryAdvancePhase());
        }

        Assert.Equal(1, match.Winner);
    }

    [Fact]
    public void TurnCap_EqualPowerIsADraw()
    {
        Match match = CreateMatch(maxTurns: 1);
        Assert.True(match.TryPlaceUnit(CreateUnit(1, health: 40, attack: 10, defense: 1, ownerId: 0), new HexCoord(0, 0)));
        Assert.True(match.TryPlaceUnit(CreateUnit(2, health: 40, attack: 10, defense: 1, ownerId: 1), new HexCoord(3, 0)));

        for (int step = 0; step < 6; step++)
        {
            Assert.True(match.TryAdvancePhase());
        }

        Assert.True(match.IsComplete);
        Assert.Null(match.Winner);
        Assert.Equal(match.GetFightingPower(0), match.GetFightingPower(1));
    }

    [Fact]
    public void GetCombatPreview_UsesTheResolverFormula()
    {
        Match match = CreateMatch();
        Unit unit = CreateUnit(1, health: 100, attack: 24, defense: 8);
        unit.Equip(new Item("sword", "Sword", EquipmentSlot.Weapon, attackBonus: 6, defenseBonus: 0));
        unit.Equip(new Item("armor", "Armor", EquipmentSlot.Armor, attackBonus: 0, defenseBonus: 3));
        var formation = new EffectDefinition(
            "formation",
            "Formation",
            EffectType.Mitigation,
            EffectTrigger.None,
            magnitude: 4,
            durationTurns: 0,
            EffectScaling.None);

        Assert.True(match.TryPlaceUnit(unit, new HexCoord(1, 1), [formation]));

        var preview = match.GetCombatPreview(unit.Id);

        Assert.Equal(30, preview.Attack);
        Assert.Equal(15, preview.Block);
    }

    private static void EndCurrentTurn(Match match)
    {
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(TurnPhase.End, match.Phase);
        Assert.True(match.TryAdvancePhase());
    }

    private static Match CreateMatch(int players = 2, int maxTurns = 10)
    {
        return new Match(new GameRules { MaxPlayers = players, MaxTurns = maxTurns }, CreateMap(4, 4));
    }

    private static GameMap CreateMap(int width, int height)
    {
        var tiles = new List<MapTile>(width * height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(x, y), TerrainType.Plain, 1));
            }
        }

        return new GameMap("test", "Test", width, height, tiles);
    }

    private static Unit CreateUnit(int id, int health = 20, int attack = 5, int defense = 1, int ownerId = 0)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(health, attack, defense, movement: 3, range: 1),
            ownerId);
    }

    private static EffectDefinition Regen(int magnitude, int duration = 0)
    {
        return new EffectDefinition(
            "mend",
            "Mend",
            EffectType.Regeneration,
            EffectTrigger.None,
            magnitude,
            duration,
            EffectScaling.None);
    }

    private static IEnumerable<HexCoord> OccupiedTiles(Match match)
    {
        foreach (HexTile tile in match.Map.Tiles)
        {
            if (tile.Occupant is not null)
            {
                yield return tile.Position;
            }
        }
    }

    private static void AssertConsistent(Match match)
    {
        var positions = new HashSet<HexCoord>();
        foreach (Unit unit in match.Units)
        {
            Assert.True(match.Map.Contains(unit.Position));
            Assert.True(positions.Add(unit.Position));
            Assert.Equal(unit.Id, match.Map.GetTile(unit.Position).Occupant);
        }

        foreach (HexTile tile in match.Map.Tiles)
        {
            if (tile.Occupant is not EntityId id)
            {
                continue;
            }

            Unit unit = Assert.Single(match.Units, candidate => candidate.Id == id);
            Assert.Equal(tile.Position, unit.Position);
        }
    }
}
