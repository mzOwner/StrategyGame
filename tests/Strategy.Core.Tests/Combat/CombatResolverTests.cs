using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Rules;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Combat;

public class CombatResolverTests
{
    [Fact]
    public void ResolveAttack_AddsEquipmentAndMitigationToBlock()
    {
        var effects = new EffectSystem();
        var resolver = new CombatResolver(effects, new GameRules { MinimumDamage = 0 });
        Unit attacker = CreateUnit(1, maxHealth: 30, attack: 20, defense: 0);
        Unit defender = CreateUnit(2, maxHealth: 40, attack: 1, defense: 5);
        defender.Equip(new Item("mail", "Mail", EquipmentSlot.Armor, attackBonus: 0, defenseBonus: 2));
        effects.Apply(
            defender.Id,
            new EffectDefinition("ward", "Ward", EffectType.Mitigation, EffectTrigger.None, 10, 0, EffectScaling.None));

        AttackResult result = resolver.ResolveAttack(attacker, defender);

        Assert.Equal(20, result.Damage.IncomingDamage);
        Assert.Equal(10, result.Damage.BlockedDamage);
        Assert.Equal(10, result.Damage.FinalDamage);
        Assert.Equal(30, defender.Stats.Health);
        Assert.False(result.DefenderDefeated);
    }

    [Fact]
    public void ResolveAttack_WhenBlockCoversTheAttack_PlacesOneDamage()
    {
        var effects = new EffectSystem();
        var resolver = new CombatResolver(effects, new GameRules { MinimumDamage = 5 });
        Unit attacker = CreateUnit(1, maxHealth: 20, attack: 10, defense: 0);
        Unit defender = CreateUnit(2, maxHealth: 20, attack: 1, defense: 40);

        AttackResult result = resolver.ResolveAttack(attacker, defender);

        Assert.Equal(1, result.Damage.FinalDamage);
        Assert.Equal(19, defender.Stats.Health);
        Assert.False(result.DefenderDefeated);
    }

    [Fact]
    public void ResolveAttack_MinimumDamage_DoesNotExceedTheRawAttack()
    {
        var effects = new EffectSystem();
        var resolver = new CombatResolver(effects, new GameRules { MinimumDamage = 10 });
        Unit attacker = CreateUnit(1, maxHealth: 20, attack: 3, defense: 0);
        Unit defender = CreateUnit(2, maxHealth: 20, attack: 1, defense: 0);

        AttackResult result = resolver.ResolveAttack(attacker, defender);

        Assert.Equal(3, result.Damage.FinalDamage);
        Assert.Equal(17, defender.Stats.Health);
    }

    private static Unit CreateUnit(int id, int maxHealth, int attack, int defense)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(maxHealth, attack, defense, movement: 3, range: 1),
            ownerId: 0);
    }
}
