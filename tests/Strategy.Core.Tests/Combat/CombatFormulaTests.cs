using Strategy.Core.Combat;
using Strategy.Core.Maps;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Combat;

public class CombatFormulaTests
{
    [Fact]
    public void TerrainBonus_ShrinksAsTheUnitsOwnStatGrows()
    {
        Assert.Equal(15, CombatFormulas.Condition(10, 5));
        Assert.Equal(326, CombatFormulas.Condition(325, 5));
        Assert.Equal(10, CombatFormulas.Condition(10, 0));
    }

    [Fact]
    public void Rage_ComesFromTheMentalValuePassedIn()
    {
        Assert.Equal(0, CombatFormulas.Rage(0));
        Assert.Equal(90, CombatFormulas.Rage(150));

        var morale = new TerrainModifier(0, 0, 0, 0, 0, 0, 0, Morale: 6);
        CombatProfile profile = CombatFormulas.Profile(10, 4, 0, 0, 0, morale);

        Assert.Equal(10, profile.Damage);
        Assert.Equal(6, morale.Morale);
    }

    [Fact]
    public void Exchange_UsesDefenseThenEvasionThenCritical()
    {
        var attacker = new CombatProfile(Damage: 30, Defense: 0, Accuracy: 100, Evasion: 0, Critical: 100);
        var defender = new CombatProfile(Damage: 0, Defense: 10, Accuracy: 0, Evasion: 100, Critical: 0);

        CombatExchange exchange = CombatFormulas.Exchange(attacker, defender, minimumDamage: 0);

        Assert.Equal(30, exchange.IncomingDamage);
        Assert.Equal(16, exchange.FinalDamage);
        Assert.Equal(14, exchange.BlockedDamage);
    }

    [Fact]
    public void Exchange_PlacesOneDamageWhenDefenseOrEvasionWouldRemoveTheHit()
    {
        var blocked = new CombatProfile(10, 0, 150, 0, 325);
        var wall = new CombatProfile(0, 40, 0, 0, 0);
        var missed = new CombatProfile(8, 0, 0, 0, 0);
        var dodger = new CombatProfile(0, 0, 0, 100, 0);
        var empty = new CombatProfile(0, 0, 100, 0, 0);

        Assert.Equal(1, CombatFormulas.Exchange(blocked, wall, minimumDamage: 5).FinalDamage);
        Assert.Equal(1, CombatFormulas.Exchange(missed, dodger, minimumDamage: 0).FinalDamage);
        Assert.Equal(0, CombatFormulas.Exchange(empty, wall, minimumDamage: 1).FinalDamage);
    }

    [Fact]
    public void StoredUnitStats_StayUnchangedWhenTheCombatProfileAppliesTerrain()
    {
        var stats = new UnitStats(40, attack: 20, defense: 9, movement: 10, range: 1, accuracy: 100, evasion: 100, critical: 100);
        var penalty = new TerrainModifier(0, 0, Damage: -1, Defense: -2, Evasion: -3, Accuracy: -4, Critical: -5, Morale: 0);

        CombatProfile profile = CombatFormulas.Profile(stats.Attack, stats.Defense, stats.Accuracy, stats.Evasion, stats.Critical, penalty);

        Assert.Equal(19, profile.Damage);
        Assert.Equal(7, profile.Defense);
        Assert.Equal(98, profile.Accuracy);
        Assert.Equal(98, profile.Evasion);
        Assert.Equal(97, profile.Critical);
        Assert.Equal(20, stats.Attack);
        Assert.Equal(100, stats.Accuracy);
        Assert.Equal(0, stats.Mental);
    }
}
