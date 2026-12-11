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
    public void Exchange_UsesDefenseThenCriticalWhenTheAttackLands()
    {
        var attacker = new CombatProfile(Damage: 30, Defense: 0, Accuracy: 100, Evasion: 0, Critical: 100);
        var defender = new CombatProfile(Damage: 0, Defense: 10, Accuracy: 0, Evasion: 100, Critical: 0);

        CombatExchange crit = CombatFormulas.Exchange(attacker, defender, minimumDamage: 0, criticalRoll: 0);
        CombatExchange normal = CombatFormulas.Exchange(attacker, defender, minimumDamage: 0, criticalRoll: 95);

        Assert.Equal(30, crit.IncomingDamage);
        Assert.Equal(37, crit.FinalDamage);
        Assert.Equal(22, normal.FinalDamage);
        Assert.Equal(95, CombatFormulas.CriticalPercent(100, 0));
        Assert.Equal(40, CombatFormulas.CriticalPercent(40, 40));
        Assert.Equal(13, CombatFormulas.CriticalBonus(30, 40, 40));
    }

    [Fact]
    public void CriticalBonus_GrowsWithTheAttackerAndShrinksWithTheDefender()
    {
        Assert.Equal(0, CombatFormulas.CriticalBonus(20, attackerCritical: 0, defenderCritical: 40));
        Assert.Equal(14, CombatFormulas.CriticalBonus(20, attackerCritical: 40, defenderCritical: 0));
        Assert.Equal(9, CombatFormulas.CriticalBonus(20, attackerCritical: 40, defenderCritical: 40));
        Assert.Equal(12, CombatFormulas.CriticalBonus(20, attackerCritical: 80, defenderCritical: 40));
        Assert.Equal(6, CombatFormulas.CriticalBonus(20, attackerCritical: 40, defenderCritical: 80));
        Assert.Equal(20, CombatFormulas.CriticalBonus(100, attackerCritical: 1, defenderCritical: 1000));
        Assert.Equal(70, CombatFormulas.CriticalBonus(100, attackerCritical: 100, defenderCritical: 0));
        Assert.Equal(100, CombatFormulas.CriticalDamagePercent(0, 40));
        Assert.Equal(120, CombatFormulas.CriticalDamagePercent(1, 1000));
        Assert.Equal(145, CombatFormulas.CriticalDamagePercent(40, 40));
        Assert.Equal(160, CombatFormulas.CriticalDamagePercent(80, 40));
        Assert.Equal(130, CombatFormulas.CriticalDamagePercent(40, 80));
        Assert.Equal(170, CombatFormulas.CriticalDamagePercent(40, 0));
    }

    [Fact]
    public void Exchange_HitChanceSquaresAccuracyAgainstEvasion()
    {
        var attacker = new CombatProfile(Damage: 30, Defense: 0, Accuracy: 40, Evasion: 0, Critical: 0);
        var defender = new CombatProfile(Damage: 0, Defense: 0, Accuracy: 0, Evasion: 60, Critical: 0);

        Assert.Equal(40, CombatFormulas.HitPercent(40, 60));
        Assert.Equal(60, CombatFormulas.HitPercent(50, 50));
        Assert.Equal(30, CombatFormulas.Exchange(attacker, defender, minimumDamage: 0, roll: 0).FinalDamage);
        Assert.Equal(30, CombatFormulas.Exchange(attacker, defender, minimumDamage: 0, roll: 39).FinalDamage);
        Assert.Equal(0, CombatFormulas.Exchange(attacker, defender, minimumDamage: 5, roll: 40).FinalDamage);
        Assert.Equal(0, CombatFormulas.Exchange(attacker, defender, minimumDamage: 5, roll: 99).FinalDamage);
        Assert.Equal(5, CombatFormulas.HitPercent(1, 1000));
        Assert.Equal(95, CombatFormulas.HitPercent(1000, 1));
        Assert.True(CombatFormulas.Lands(1, 1000, 0));
        Assert.False(CombatFormulas.Lands(1, 1000, 5));
        Assert.True(CombatFormulas.Lands(1000, 1, 94));
        Assert.False(CombatFormulas.Lands(1000, 1, 95));
        Assert.True(CombatFormulas.Lands(0, 0, 0));
        Assert.True(CombatFormulas.Lands(0, 60, 0));
        Assert.False(CombatFormulas.Lands(0, 60, 5));
        Assert.True(CombatFormulas.Lands(40, 0, 0));
    }

    [Fact]
    public void Exchange_PlacesOneDamageWhenDefenseRemovesTheHit()
    {
        var blocked = new CombatProfile(10, 0, 150, 0, 325);
        var wall = new CombatProfile(0, 40, 0, 0, 0);
        var empty = new CombatProfile(0, 0, 100, 0, 0);

        Assert.Equal(1, CombatFormulas.Exchange(blocked, wall, minimumDamage: 5).FinalDamage);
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
