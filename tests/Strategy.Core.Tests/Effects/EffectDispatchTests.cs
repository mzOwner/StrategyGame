using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Effects;

public class EffectDispatchTests
{
    [Fact]
    public void DamageTriggers_HitOnlyTheAttackerAndTheDefender()
    {
        Match match = Battle();
        Unit attacker = Unit(1, attack: 10, defense: 0, ownerId: 0);
        Unit defender = Unit(2, attack: 1, defense: 0, ownerId: 1);
        Unit bystander = Unit(3, attack: 1, defense: 0, ownerId: 1);
        attacker.ApplyDamage(10);
        defender.ApplyDamage(0);
        bystander.ApplyDamage(5);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0), [Heal("sting", EffectTrigger.DamageDealt, 3)]));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0), [Heal("burnback", EffectTrigger.DamageTaken, 5)]));
        Assert.True(match.TryPlaceUnit(bystander, HexCoord.FromOddR(0, 1), [Heal("burnback", EffectTrigger.DamageTaken, 5)]));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.True(result.Countered);
        Assert.Equal(1, result.CounterDamage.FinalDamage);
        Assert.Equal(32, attacker.Stats.Health);
        Assert.Equal(35, defender.Stats.Health);
        Assert.Equal(35, bystander.Stats.Health);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void BlockedAttack_PlacesOneDamageAndDispatchesDamageTriggers()
    {
        Match match = Battle();
        Unit attacker = Unit(1, attack: 4, defense: 0, ownerId: 0);
        Unit defender = Unit(2, attack: 1, defense: 20, ownerId: 1);
        attacker.ApplyDamage(10);
        defender.ApplyDamage(15);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0), [Heal("sting", EffectTrigger.DamageDealt, 3)]));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0), [Heal("burnback", EffectTrigger.DamageTaken, 9)]));

        Assert.True(match.TryAttack(attacker.Id, defender.Id, out AttackResult result));

        Assert.Equal(1, result.Damage.FinalDamage);
        Assert.True(result.Countered);
        Assert.Equal(1, result.CounterDamage.FinalDamage);
        Assert.Equal(32, attacker.Stats.Health);
        Assert.Equal(33, defender.Stats.Health);
    }

    [Fact]
    public void SkillUse_DispatchesAbilityActivationForTheCaster()
    {
        Match match = Battle();
        Unit caster = Unit(1, attack: 4, defense: 0, ownerId: 0);
        caster.ApplyDamage(10);
        EffectDefinition backlash = Heal("backlash", EffectTrigger.SkillCast, 4);
        var skill = new Skill("spark", "Spark", SkillTarget.Self, power: 0, range: 0, cooldownTurns: 0, backlash);
        caster.Learn(skill);
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0)));

        Assert.True(match.TryUseSkill(caster.Id, "spark", caster.Id));

        Assert.Equal(34, caster.Stats.Health);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.False(match.IsNormalActivationComplete(caster.Id));
    }

    private static EffectDefinition Heal(string id, EffectTrigger trigger, int magnitude)
    {
        return new EffectDefinition(id, id, EffectType.Regeneration, trigger, magnitude, durationTurns: 1, EffectScaling.None);
    }

    private static Match Battle()
    {
        var tiles = new List<MapTile>();
        for (int column = 0; column < 3; column++)
        {
            tiles.Add(new MapTile(HexCoord.FromOddR(column, 0), TerrainType.Plain, 1, passable: true));
            tiles.Add(new MapTile(HexCoord.FromOddR(column, 1), TerrainType.Plain, 1, passable: true));
        }

        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, new GameMap("row", "Row", 3, 2, tiles));
    }

    private static Unit Unit(int id, int attack, int defense, int ownerId)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(40, attack, defense, movement: 3, range: 1),
            ownerId);
    }
}
