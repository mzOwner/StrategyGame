using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Combat;

public class CounterattackTests
{
    [Fact]
    public void Attack_CounterattacksWhenTheAttackerIsInTheDefendersRange()
    {
        Match match = Battle(3, 1);
        Unit attacker = Unit(1, attack: 6, defense: 0, range: 1);
        Unit defender = Unit(2, attack: 4, defense: 0, range: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.Equal(6, result.Damage.FinalDamage);
        Assert.True(result.Countered);
        Assert.Equal(4, result.CounterDamage.FinalDamage);
        Assert.False(result.AttackerDefeated);
        Assert.Equal(34, defender.Stats.Health);
        Assert.Equal(36, attacker.Stats.Health);
        Assert.False(match.HasAttackAction(attacker.Id));
        Assert.True(match.HasAttackAction(defender.Id));
        Assert.False(match.IsNormalActivationComplete(defender.Id));
    }

    [Fact]
    public void Counterattack_HasNoChargeLimit()
    {
        Match match = Battle(3, 2);
        Unit first = Unit(1, attack: 5, defense: 0, range: 1);
        Unit second = Unit(3, attack: 5, defense: 0, range: 1);
        Unit defender = Unit(2, attack: 3, defense: 0, range: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(first, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(second, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryFinishActivation(defender.Id));
        Assert.False(match.HasAttackAction(defender.Id));

        Assert.True(match.TryAttack(first.Id, defender.Id, out AttackResult firstHit));
        Assert.True(match.TryAttack(second.Id, defender.Id, out AttackResult secondHit));

        Assert.True(firstHit.Countered);
        Assert.Equal(3, firstHit.CounterDamage.FinalDamage);
        Assert.True(secondHit.Countered);
        Assert.Equal(3, secondHit.CounterDamage.FinalDamage);
        Assert.Equal(37, first.Stats.Health);
        Assert.Equal(37, second.Stats.Health);
        Assert.Equal(30, defender.Stats.Health);
        Assert.False(match.HasAttackAction(defender.Id));
        Assert.True(match.IsNormalActivationComplete(defender.Id));
    }

    [Fact]
    public void Counterattack_DoesNotHappenWhenTheAttackerIsOutsideTheDefendersRange()
    {
        Match match = Battle(3, 1);
        Unit attacker = Unit(1, attack: 8, defense: 0, range: 2);
        Unit defender = Unit(2, attack: 9, defense: 0, range: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(2, 0)));
        Assert.True(match.IsWithinAttackRange(attacker.Id, defender.Position));
        Assert.False(match.IsWithinAttackRange(defender.Id, attacker.Position));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.False(result.Countered);
        Assert.Equal(0, result.CounterDamage.FinalDamage);
        Assert.Equal(40, attacker.Stats.Health);
        Assert.Equal(32, defender.Stats.Health);
    }

    [Fact]
    public void Counterattack_DoesNotHappenInsideTheDefendersMinimumRange()
    {
        Match match = Battle(3, 1);
        Unit attacker = Unit(1, attack: 8, defense: 0, range: 1);
        Unit defender = new Unit(
            new EntityId(2),
            "test",
            "Test",
            new UnitStats(40, attack: 9, defense: 0, movement: 3, range: 2, minimumRange: 2),
            ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));
        Assert.True(match.IsWithinAttackRange(attacker.Id, defender.Position));
        Assert.False(match.IsWithinAttackRange(defender.Id, attacker.Position));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.False(result.Countered);
        Assert.Equal(0, result.CounterDamage.FinalDamage);
        Assert.Equal(40, attacker.Stats.Health);
    }

    [Fact]
    public void Counterattack_DoesNotHappenWhenTheDefenderIsStunned()
    {
        Match match = Battle(2, 1);
        Unit attacker = Unit(1, attack: 7, defense: 0, range: 1);
        Unit defender = Unit(2, attack: 12, defense: 0, range: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0), [MoraleShift(-5)]));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.False(result.Countered);
        Assert.Equal(40, attacker.Stats.Health);
        Assert.True(defender.Stats.Health < 40);
    }

    [Fact]
    public void Counterattack_DoesNotHappenWhenASkillForbidsIt()
    {
        Match match = Battle(2, 1);
        Unit attacker = Unit(1, attack: 7, defense: 0, range: 1);
        Unit defender = Unit(2, attack: 12, defense: 0, range: 1, ownerId: 1);
        defender.Learn(new Skill(
            "guard",
            "Guard",
            SkillTarget.Self,
            power: 0,
            range: 0,
            cooldownTurns: 0,
            effect: null,
            preventsCounterattack: true));
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.False(result.Countered);
        Assert.Equal(40, attacker.Stats.Health);
        Assert.Equal(33, defender.Stats.Health);
        Assert.True(match.HasAttackAction(defender.Id));
    }

    [Fact]
    public void Counterattack_DoesNotHappenWhenTheAttackDefeatsTheDefender()
    {
        Match match = Battle(2, 1);
        Unit attacker = Unit(1, attack: 20, defense: 0, range: 1, health: 15);
        Unit defender = Unit(2, attack: 20, defense: 0, range: 1, ownerId: 1, health: 10);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.True(result.DefenderDefeated);
        Assert.False(result.Countered);
        Assert.False(result.AttackerDefeated);
        Assert.Equal(15, attacker.Stats.Health);
        Assert.False(defender.IsAlive);
        Assert.Null(match.FindUnit(defender.Id));
        Assert.Null(match.FindUnitAt(defender.Position));
        Assert.Null(match.Map.GetTile(defender.Position).Occupant);
    }

    [Fact]
    public void Counterattack_CanDefeatTheAttackerWithoutStrikingAgain()
    {
        Match match = Battle(2, 1);
        Unit attacker = Unit(1, attack: 10, defense: 0, range: 1, health: 8);
        Unit defender = Unit(2, attack: 12, defense: 0, range: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.True(result.Countered);
        Assert.True(result.AttackerDefeated);
        Assert.False(attacker.IsAlive);
        Assert.Equal(30, defender.Stats.Health);
        Assert.True(match.HasAttackAction(defender.Id));
        Assert.Null(match.FindUnit(attacker.Id));
        Assert.Null(match.Map.GetTile(HexCoord.FromOddR(0, 0)).Occupant);
    }

    [Fact]
    public void DefeatedUnit_LeavesTheHexOpenForAnotherUnit()
    {
        Match match = Battle(3, 1);
        Unit attacker = Unit(1, attack: 20, defense: 0, range: 1);
        Unit ally = Unit(3, attack: 1, defense: 0, range: 1);
        Unit defender = Unit(2, attack: 1, defense: 0, range: 1, ownerId: 1, health: 10);
        HexCoord vacated = HexCoord.FromOddR(1, 0);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, vacated));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(2, 0)));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.True(result.DefenderDefeated);
        Assert.False(defender.IsAlive);
        Assert.Null(match.FindUnit(defender.Id));
        Assert.Null(match.FindUnitAt(vacated));
        Assert.DoesNotContain(match.Units, unit => unit.Id == defender.Id);
        Assert.True(match.TryMoveUnit(ally.Id, vacated));
        Assert.Equal(vacated, ally.Position);
        Assert.Equal(ally.Id, match.Map.GetTile(vacated).Occupant);
    }

    [Fact]
    public void RejectedAttack_DoesNotCounterattack()
    {
        Match match = Battle(3, 1);
        Unit attacker = Unit(1, attack: 8, defense: 0, range: 1);
        Unit defender = Unit(2, attack: 8, defense: 0, range: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(2, 0)));

        Assert.False(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.False(result.Countered);
        Assert.Equal(40, attacker.Stats.Health);
        Assert.Equal(40, defender.Stats.Health);
        Assert.True(match.HasAttackAction(attacker.Id));
    }

    private static EffectDefinition MoraleShift(int steps)
    {
        return new EffectDefinition(
            "broken",
            "Broken",
            EffectType.Passive,
            EffectTrigger.None,
            magnitude: 0,
            durationTurns: 0,
            EffectScaling.None,
            moraleBonus: steps);
    }

    private static Match Battle(int columns, int rows)
    {
        var tiles = new List<MapTile>(columns * rows);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(column, row), TerrainType.Plain, movementCost: 1, passable: true));
            }
        }

        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, new GameMap("counter", "Counter", columns, rows, tiles));
    }

    private static Unit Unit(int id, int attack, int defense, int range, int ownerId = 0, int health = 40)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(health, attack, defense, movement: 3, range),
            ownerId);
    }
}
