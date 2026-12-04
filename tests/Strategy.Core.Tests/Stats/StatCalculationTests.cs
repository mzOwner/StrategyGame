using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Stats;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Stats;

public class StatCalculationTests
{
    [Fact]
    public void BaseStats_AddUnitGeneralAndItemsWithoutWritingThemBack()
    {
        Unit unit = CreateStandardUnit();
        unit.Appoint(CreateGeneral());
        EquipStandard(unit);
        Match match = Battle(Row(TerrainType.Plain));

        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0)));
        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(20, stats.Base.Damage);
        Assert.Equal(6, stats.Base.Defense);
        Assert.Equal(8, stats.Base.Accuracy);
        Assert.Equal(6, stats.Base.Evasion);
        Assert.Equal(8, stats.Base.Movement);
        Assert.Equal(5, stats.Base.Critical);
        Assert.Equal(10, unit.Stats.Attack);
        Assert.Equal(5, unit.Stats.Movement);
        Assert.Equal(0, unit.Stats.Mental);

        unit.Equip(new Item("banner", "Banner", EquipmentSlot.Accessory, attackBonus: 9, defenseBonus: 0));
        Assert.Throws<InvalidOperationException>(() => unit.Appoint(CreateGeneral()));

        StatBreakdown after = match.GetStatBreakdown(unit.Id);
        Assert.Equal(stats.Base, after.Base);
        Assert.Equal(20, after.Effective.Damage);
    }

    [Fact]
    public void Mental_UsesGeneralAndItemsAndCanStillBeModifiedInBattle()
    {
        Unit unit = CreateStandardUnit();
        unit.Appoint(CreateGeneral());
        EquipStandard(unit);
        var focus = StatEffect("focus", EffectType.Active, StatId.Mental, 3);
        Match match = Battle(Row(TerrainType.Plain));

        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [focus]));
        StatBreakdown stats = match.GetStatBreakdown(unit.Id);
        CombatPreview preview = match.GetCombatPreview(unit.Id);

        Assert.Equal(0, unit.Stats.Mental);
        Assert.Equal(47, stats.Base.Mental);
        Assert.Equal(3, stats.Buffs.Mental);
        Assert.Equal(0, stats.Debuffs.Mental);
        Assert.Equal(50, stats.Effective.Mental);
        Assert.Equal(match.GetRage(unit.Id), preview.Rage);
        Assert.Equal(0, stats.Passive.Mental);
        Assert.Equal(0, stats.Terrain.Mental);
        Assert.Equal(0, stats.Morale.Mental);
    }

    [Fact]
    public void MaximumHp_IncludesConditionalPassiveOnlyWhenTheConditionHoldsAtInitialization()
    {
        EffectDefinition oath = StatEffect(
            "oath",
            EffectType.Passive,
            StatId.MaximumHealth,
            8,
            requiresTerrain: TerrainType.Forest);
        EffectDefinition swell = StatEffect("swell", EffectType.Active, StatId.MaximumHealth, 30);

        Unit inForest = PreparedUnit();
        Match forest = Battle(Row(TerrainType.Forest));
        Assert.True(forest.TryPlaceUnit(inForest, HexCoord.FromOddR(0, 0), [oath, swell]));
        StatBreakdown forestStats = forest.GetStatBreakdown(inForest.Id);

        Assert.Equal(63, forestStats.MaximumHp);
        Assert.Equal(63, forestStats.CurrentHp);
        Assert.Equal(63, inForest.Stats.MaxHealth);
        Assert.Equal(40, inForest.Stats.AttributeHealth);
        Assert.Equal(0, forestStats.Passive.Damage);

        Unit onPlain = PreparedUnit(id: 2);
        Match plain = Battle(Row(TerrainType.Plain));
        Assert.True(plain.TryPlaceUnit(onPlain, HexCoord.FromOddR(0, 0), [oath, swell]));

        Assert.Equal(55, plain.GetStatBreakdown(onPlain.Id).MaximumHp);
        Assert.Equal(55, onPlain.Stats.Health);
    }

    [Fact]
    public void MaximumHp_StaysFixedWhenBuffsTerrainAndMoraleChange()
    {
        EffectDefinition oath = StatEffect(
            "oath",
            EffectType.Passive,
            StatId.MaximumHealth,
            8,
            requiresTerrain: TerrainType.Forest);
        Unit unit = PreparedUnit();
        var swell = StatEffect("swell", EffectType.Active, StatId.MaximumHealth, 30);
        unit.Learn(new Skill("swell", "Swell", SkillTarget.Self, 0, 0, 0, swell));
        var cheer = StatEffect(
            "cheer",
            EffectType.Active,
            StatId.Damage,
            4,
            layer: ModifierLayer.Morale,
            moraleBonus: 2);
        Match match = Battle(Row(TerrainType.Forest, TerrainType.Plain));

        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [oath, cheer]));
        Assert.True(match.TryUseSkill(unit.Id, "swell", unit.Id));
        Assert.True(match.TryMoveUnit(unit.Id, HexCoord.FromOddR(1, 0)));

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);
        Assert.Equal(63, stats.MaximumHp);
        Assert.Equal(63, unit.Stats.MaxHealth);
        Assert.Equal(5, stats.Morale.Damage);
        Assert.Equal(MoraleRank.Maximum, stats.MoraleScore);
        Assert.Equal(TerrainType.Plain, match.GetTerrainContext(unit.Id).Definition.Terrain);
        Assert.Equal(63, stats.CurrentHp);
    }

    [Fact]
    public void CurrentHp_ChangesThroughDamageAndHealingAndCannotExceedMaximum()
    {
        Unit unit = PreparedUnit();
        EffectDefinition oath = StatEffect(
            "oath",
            EffectType.Passive,
            StatId.MaximumHealth,
            8,
            requiresTerrain: TerrainType.Forest);
        Match match = Battle(Row(TerrainType.Forest));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [oath]));

        unit.ApplyDamage(10);
        Assert.Equal(53, unit.Stats.Health);
        Assert.Equal(53, match.GetStatBreakdown(unit.Id).CurrentHp);

        unit.Heal(4);
        Assert.Equal(57, unit.Stats.Health);
        unit.Heal(100);
        Assert.Equal(63, unit.Stats.Health);
        Assert.Equal(63, unit.Stats.MaxHealth);

        unit.ApplyDamage(100);
        Assert.Equal(0, unit.Stats.Health);
        unit.Heal(5);
        Assert.Equal(0, unit.Stats.Health);
        Assert.Equal(63, match.GetStatBreakdown(unit.Id).MaximumHp);
    }

    [Fact]
    public void ConditionalPassive_AppliesOnlyOnItsTerrainAndLeavesBaseUntouched()
    {
        var vantage = StatEffect(
            "vantage",
            EffectType.Passive,
            StatId.Damage,
            6,
            requiresTerrain: TerrainType.Hill);
        Unit unit = CreateUnit(attack: 10, defense: 0);
        Match match = Battle(Row(TerrainType.Hill, TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [vantage]));

        StatBreakdown onHill = match.GetStatBreakdown(unit.Id);
        int conditioned = CombatFormulas.Condition(onHill.Base.Damage, 5);

        Assert.Equal(10, onHill.Base.Damage);
        Assert.Equal(6, onHill.Passive.Damage);
        Assert.Equal(conditioned - onHill.Base.Damage, onHill.Terrain.Damage);
        Assert.Equal(onHill.Base.Damage + onHill.Passive.Damage + onHill.Terrain.Damage, onHill.Effective.Damage);
        Assert.Equal(10, unit.Stats.Attack);
        AssertCombatAgrees(match, unit.Id);

        Assert.True(match.TryMoveUnit(unit.Id, HexCoord.FromOddR(1, 0)));
        StatBreakdown onPlain = match.GetStatBreakdown(unit.Id);

        Assert.Equal(10, onPlain.Base.Damage);
        Assert.Equal(0, onPlain.Passive.Damage);
        Assert.Equal(0, onPlain.Terrain.Damage);
        Assert.Equal(10, onPlain.Effective.Damage);
        Assert.Equal(10, unit.Stats.Attack);
        Assert.Equal(TerrainModifier.None, match.GetTerrainContext(unit.Id).Modifier);
    }

    [Fact]
    public void HillAndForest_ContributeOnlyTheirConfiguredTerrainLayer()
    {
        Unit attacker = CreateUnit(id: 1, attack: 10, defense: 0);
        Unit defender = CreateUnit(id: 2, attack: 1, defense: 4, ownerId: 1);
        Match match = Battle(Row(TerrainType.Hill, TerrainType.Forest));
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        StatBreakdown hill = match.GetStatBreakdown(attacker.Id);
        StatBreakdown forest = match.GetStatBreakdown(defender.Id);
        CombatPreview attackPreview = match.GetCombatPreview(attacker.Id);
        CombatPreview defensePreview = match.GetCombatPreview(defender.Id);
        AttackResult result = match.ResolveAttack(attacker.Id, defender.Id);

        Assert.Equal(10, hill.Base.Damage);
        Assert.Equal(5, hill.Terrain.Damage);
        Assert.Equal(15, hill.Effective.Damage);
        Assert.Equal(0, hill.Passive.Damage);
        Assert.Equal(4, forest.Base.Defense);
        Assert.Equal(7, forest.Terrain.Defense);
        Assert.Equal(11, forest.Effective.Defense);
        Assert.Equal(15, attackPreview.Attack);
        Assert.Equal(11, defensePreview.Block);
        Assert.Equal(15, result.Damage.IncomingDamage);
        Assert.Equal(4, defender.Stats.Defense);
    }

    [Fact]
    public void Water_RemovesAPercentageOfBaseStatsAndDoesNotChangeMorale()
    {
        var attacker = new Unit(
            new EntityId(1),
            "test",
            "Test",
            new UnitStats(40, attack: 20, defense: 9, movement: 10, range: 1, accuracy: 100, evasion: 100, critical: 100),
            ownerId: 0);
        Unit defender = CreateUnit(id: 2, attack: 1, defense: 0, ownerId: 1);
        Match match = Battle(Row(TerrainType.Water, TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        StatBreakdown stats = match.GetStatBreakdown(attacker.Id);
        CombatPreview preview = match.GetCombatPreview(attacker.Id);
        AttackResult result = match.ResolveAttack(attacker.Id, defender.Id);

        Assert.Equal(20, stats.Base.Damage);
        Assert.Equal(9, stats.Base.Defense);
        Assert.Equal(100, stats.Base.Accuracy);
        Assert.Equal(100, stats.Base.Evasion);
        Assert.Equal(100, stats.Base.Critical);
        Assert.Equal(-2, stats.Terrain.Damage);
        Assert.Equal(-1, stats.Terrain.Defense);
        Assert.Equal(-10, stats.Terrain.Accuracy);
        Assert.Equal(-10, stats.Terrain.Evasion);
        Assert.Equal(-10, stats.Terrain.Critical);
        Assert.Equal(0, stats.Morale.Damage);
        Assert.Equal(0, stats.Morale.Defense);
        Assert.Equal(0, stats.MoraleScore);
        Assert.Equal(0, match.GetTerrainContext(attacker.Id).Modifier.Damage);
        Assert.Equal(10, match.GetTerrainContext(attacker.Id).Modifier.StatPenaltyPercent);
        Assert.Equal(0, match.GetTerrainContext(attacker.Id).Modifier.Morale);
        Assert.Equal(18, preview.Attack);
        Assert.Equal(8, preview.Block);
        Assert.Equal(90, preview.Accuracy);
        Assert.Equal(90, preview.Evasion);
        Assert.Equal(90, preview.Critical);
        Assert.Equal(0, preview.Morale);
        Assert.Equal(preview.Attack, result.Damage.IncomingDamage);
        Assert.Equal(20, attacker.Stats.Attack);
        Assert.Equal(100, attacker.Stats.Accuracy);
        AssertLayersSum(stats);
    }

    [Fact]
    public void NavalMorale_ClampsToTheTopRankAndDoesNotAddWaterPenalties()
    {
        Unit unit = CreateUnit(attack: 20, defense: 9, movement: 10);
        Match match = Battle(Row(TerrainType.Water, TerrainType.Plain, TerrainType.Plain, TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [Naval()]));

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);
        CombatPreview preview = match.GetCombatPreview(unit.Id);

        Assert.Equal(20, stats.Base.Damage);
        Assert.Equal(0, stats.Terrain.Damage);
        Assert.Equal(0, stats.Terrain.Defense);
        Assert.Equal(0, stats.Terrain.Accuracy);
        Assert.Equal(0, stats.Terrain.Evasion);
        Assert.Equal(0, stats.Terrain.Critical);
        Assert.Equal(6, stats.MoraleScore);
        Assert.Equal(1, stats.Morale.Damage);
        Assert.Equal(21, preview.Attack);
        Assert.Equal(10, preview.Block);
        Assert.Equal(6, preview.Morale);
        Assert.Contains(HexCoord.FromOddR(3, 0), match.GetReachableTiles(unit.Id));
    }

    [Fact]
    public void MoraleModifier_StaysInTheMoraleLayer()
    {
        var cheer = StatEffect(
            "cheer",
            EffectType.Active,
            StatId.Damage,
            4,
            layer: ModifierLayer.Morale,
            moraleBonus: 2);
        Unit unit = CreateUnit(attack: 10, defense: 3);
        Match match = Battle(Row(TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [cheer]));

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(10, stats.Base.Damage);
        Assert.Equal(0, stats.Buffs.Damage);
        Assert.Equal(0, stats.Debuffs.Damage);
        Assert.Equal(0, stats.Passive.Damage);
        Assert.Equal(0, stats.Terrain.Damage);
        Assert.Equal(5, stats.Morale.Damage);
        Assert.Equal(1, stats.Morale.Defense);
        Assert.Equal(1, stats.Morale.Mental);
        Assert.Equal(MoraleRank.Maximum, stats.MoraleScore);
        Assert.Equal(15, stats.Effective.Damage);
        Assert.Equal(MoraleRank.Maximum, match.GetCombatPreview(unit.Id).Morale);
        Assert.Equal(15, match.GetCombatPreview(unit.Id).Attack);
        Assert.Equal(10, unit.Stats.Attack);
    }

    [Fact]
    public void TimedDamage_PutsABonusInBuffsAndAPenaltyInDebuffs()
    {
        var bolster = StatEffect(
            "bolster",
            EffectType.Active,
            StatId.Damage,
            10,
            duration: 2,
            activation: ActivationTrigger.PlayerTurnEnd);
        var weaken = StatEffect(
            "weaken",
            EffectType.Active,
            StatId.Damage,
            -10,
            duration: 2,
            activation: ActivationTrigger.PlayerTurnEnd);
        Unit unit = CreateUnit(attack: 10, defense: 0);
        Match match = Battle(Row(TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [bolster, weaken]));

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(10, stats.Base.Damage);
        Assert.Equal(10, stats.Buffs.Damage);
        Assert.Equal(-10, stats.Debuffs.Damage);
        Assert.Equal(0, stats.Passive.Damage);
        Assert.Equal(0, stats.Terrain.Damage);
        Assert.Equal(0, stats.Morale.Damage);
        Assert.Equal(10, stats.Effective.Damage);
        Assert.Equal(10, match.GetCombatPreview(unit.Id).Attack);
        Assert.Equal(10, unit.Stats.Attack);
    }

    [Fact]
    public void BuffAndDebuff_ModifyEffectiveStatsUntilTheirOwnTriggersExpire()
    {
        var valor = StatEffect(
            "valor",
            EffectType.Active,
            StatId.Damage,
            10,
            duration: 2,
            activation: ActivationTrigger.PlayerTurnEnd);
        var exposed = StatEffect(
            "exposed",
            EffectType.Active,
            StatId.Defense,
            -3,
            duration: 1,
            activation: ActivationTrigger.OwnerTurnEnd);
        var stride = StatEffect(
            "stride",
            EffectType.Active,
            StatId.Movement,
            4,
            duration: 1,
            activation: ActivationTrigger.OwnerTurnStart);
        Unit unit = CreateUnit(attack: 10, defense: 8, movement: 6);
        Match match = Battle(Row(TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [valor, exposed, stride]));

        StatBreakdown initial = match.GetStatBreakdown(unit.Id);
        Assert.Equal(10, initial.Base.Damage);
        Assert.Equal(10, initial.Buffs.Damage);
        Assert.Equal(0, initial.Debuffs.Damage);
        Assert.Equal(-3, initial.Debuffs.Defense);
        Assert.Equal(0, initial.Buffs.Defense);
        Assert.Equal(4, initial.Buffs.Movement);
        Assert.Equal(0, initial.Debuffs.Movement);
        Assert.Equal(20, initial.Effective.Damage);
        Assert.Equal(5, initial.Effective.Defense);
        Assert.Equal(10, initial.Effective.Movement);
        Assert.Equal(20, match.GetCombatPreview(unit.Id).Attack);
        Assert.Equal(6, unit.Stats.Movement);
        Assert.Equal(10, unit.Stats.Attack);

        EndCurrentTurn(match);
        StatBreakdown afterOwnerEnd = match.GetStatBreakdown(unit.Id);
        Assert.Equal(10, afterOwnerEnd.Buffs.Damage);
        Assert.Equal(0, afterOwnerEnd.Debuffs.Defense);
        Assert.Equal(4, afterOwnerEnd.Buffs.Movement);
        Assert.Equal(20, afterOwnerEnd.Effective.Damage);
        Assert.Equal(8, afterOwnerEnd.Effective.Defense);
        Assert.Equal(10, afterOwnerEnd.Effective.Movement);

        EndCurrentTurn(match);
        StatBreakdown expired = match.GetStatBreakdown(unit.Id);
        Assert.Equal(0, expired.Buffs.Damage);
        Assert.Equal(0, expired.Debuffs.Damage);
        Assert.Equal(0, expired.Debuffs.Defense);
        Assert.Equal(0, expired.Buffs.Movement);
        Assert.Equal(0, expired.Debuffs.Movement);
        Assert.Equal(10, expired.Effective.Damage);
        Assert.Equal(8, expired.Effective.Defense);
        Assert.Equal(6, expired.Effective.Movement);
        Assert.Equal(10, expired.Base.Damage);
        Assert.Equal(6, unit.Stats.Movement);
        Assert.Equal(10, match.GetCombatPreview(unit.Id).Attack);
    }

    [Fact]
    public void SimultaneousModifiers_StayInSeparateLayers()
    {
        var vantage = StatEffect("vantage", EffectType.Passive, StatId.Damage, 5);
        var valor = StatEffect("valor", EffectType.Active, StatId.Damage, 10);
        var exposed = StatEffect("exposed", EffectType.Active, StatId.Defense, -4);
        var ward = new EffectDefinition(
            "ward",
            "Ward",
            EffectType.Mitigation,
            EffectTrigger.None,
            magnitude: 3,
            durationTurns: 0,
            EffectScaling.None);
        Unit unit = CreateUnit(attack: 10, defense: 6);
        Match match = Battle(Row(TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [vantage, valor, exposed, ward]));

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(10, stats.Base.Damage);
        Assert.Equal(6, stats.Base.Defense);
        Assert.Equal(5, stats.Passive.Damage);
        Assert.Equal(0, stats.Passive.Defense);
        Assert.Equal(10, stats.Buffs.Damage);
        Assert.Equal(0, stats.Debuffs.Damage);
        Assert.Equal(3, stats.Buffs.Defense);
        Assert.Equal(-4, stats.Debuffs.Defense);
        Assert.Equal(0, stats.Terrain.Damage);
        Assert.Equal(0, stats.Morale.Damage);
        Assert.Equal(25, stats.Effective.Damage);
        Assert.Equal(5, stats.Effective.Defense);
        Assert.Equal(25, match.GetCombatPreview(unit.Id).Attack);
        Assert.Equal(5, match.GetCombatPreview(unit.Id).Block);
        Assert.Equal(10, unit.Stats.Attack);
        Assert.Equal(6, unit.Stats.Defense);
        AssertLayersSum(stats);
    }

    [Fact]
    public void StackingPolicies_AddRefreshOrLeaveTheExistingModifier()
    {
        Assert.Equal(20, DamageAfterSecondApplication(StackingPolicy.Stack));
        Assert.Equal(10, DamageAfterSecondApplication(StackingPolicy.Refresh));
        Assert.Equal(10, DamageAfterSecondApplication(StackingPolicy.Ignore));
    }

    [Fact]
    public void EffectiveMovement_DoesNotReplaceTerrainRestrictionsOrTheMovementAttribute()
    {
        var stride = StatEffect("stride", EffectType.Active, StatId.Movement, 10);
        Match water = new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, Row(TerrainType.Water, TerrainType.Water, TerrainType.Water, TerrainType.Water));
        Unit swimmer = CreateUnit(movement: 5);
        Assert.True(water.TryPlaceUnit(swimmer, HexCoord.FromOddR(0, 0), [stride]));

        Assert.Equal(5, swimmer.Stats.Movement);
        Assert.Equal(10, water.GetStatBreakdown(swimmer.Id).Buffs.Movement);
        Assert.Equal(0, water.GetStatBreakdown(swimmer.Id).Debuffs.Movement);
        Assert.Equal(15, water.GetStatBreakdown(swimmer.Id).Effective.Movement);
        Assert.Equal(15, water.GetRemainingMovement(swimmer.Id));
        Assert.Contains(HexCoord.FromOddR(2, 0), water.GetReachableTiles(swimmer.Id));
        Assert.DoesNotContain(HexCoord.FromOddR(3, 0), water.GetReachableTiles(swimmer.Id));
        Assert.False(water.TryMoveUnit(swimmer.Id, HexCoord.FromOddR(3, 0)));
        Assert.Equal(5, swimmer.Stats.Movement);

        Match navalMatch = new Match(
            new GameRules { MaxPlayers = 2, MaxTurns = 4 },
            Row(TerrainType.Water, TerrainType.Water, TerrainType.Water, TerrainType.Water));
        Unit ship = CreateUnit(id: 2, movement: 5);
        Assert.True(navalMatch.TryPlaceUnit(ship, HexCoord.FromOddR(0, 0), [Naval()]));
        Assert.Equal(5, ship.Stats.Movement);
        Assert.Contains(HexCoord.FromOddR(3, 0), navalMatch.GetReachableTiles(ship.Id));

        Match plains = new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, Row(Enumerable.Repeat(TerrainType.Plain, 10).ToArray()));
        Unit runner = CreateUnit(id: 3, movement: 5);
        Assert.True(plains.TryPlaceUnit(runner, HexCoord.FromOddR(0, 0), [stride]));
        Assert.Equal(5, runner.Stats.Movement);
        Assert.Contains(HexCoord.FromOddR(8, 0), plains.GetReachableTiles(runner.Id));

        var shackled = StatEffect("shackled", EffectType.Active, StatId.Movement, -3);
        Match slowed = new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, Row(Enumerable.Repeat(TerrainType.Plain, 8).ToArray()));
        Unit walker = CreateUnit(id: 4, movement: 5);
        Assert.True(slowed.TryPlaceUnit(walker, HexCoord.FromOddR(0, 0), [shackled]));
        Assert.Equal(5, walker.Stats.Movement);
        Assert.Equal(0, slowed.GetStatBreakdown(walker.Id).Buffs.Movement);
        Assert.Equal(-3, slowed.GetStatBreakdown(walker.Id).Debuffs.Movement);
        Assert.Equal(2, slowed.GetStatBreakdown(walker.Id).Effective.Movement);
        Assert.Contains(HexCoord.FromOddR(2, 0), slowed.GetReachableTiles(walker.Id));
        Assert.DoesNotContain(HexCoord.FromOddR(3, 0), slowed.GetReachableTiles(walker.Id));
    }

    private static int DamageAfterSecondApplication(StackingPolicy stacking)
    {
        var valor = StatEffect(
            "valor",
            EffectType.Active,
            StatId.Damage,
            10,
            duration: 5,
            stacking: stacking);
        Unit unit = CreateUnit(attack: 10, defense: 1);
        unit.Learn(new Skill("rally", "Rally", SkillTarget.Self, 0, 0, 0, valor));
        Match match = Battle(Row(TerrainType.Plain));
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [valor]));
        Assert.Equal(10, match.GetStatBreakdown(unit.Id).Buffs.Damage);
        Assert.True(match.TryUseSkill(unit.Id, "rally", unit.Id));
        return match.GetStatBreakdown(unit.Id).Buffs.Damage;
    }

    private static void AssertCombatAgrees(Match match, EntityId unitId)
    {
        StatBreakdown stats = match.GetStatBreakdown(unitId);
        CombatPreview preview = match.GetCombatPreview(unitId);
        Assert.Equal(stats.Effective.Damage, preview.Attack);
        Assert.Equal(stats.Effective.Defense, preview.Block);
        Assert.Equal(stats.Effective.Accuracy, preview.Accuracy);
        Assert.Equal(stats.Effective.Evasion, preview.Evasion);
        Assert.Equal(stats.Effective.Critical, preview.Critical);
        Assert.Equal(stats.MoraleScore, preview.Morale);
        Assert.Equal(match.GetRage(unitId), preview.Rage);
        AssertLayersSum(stats);
    }

    private static void AssertLayersSum(StatBreakdown stats)
    {
        StatVector sum = stats.Passive + stats.Terrain + stats.Morale + stats.Buffs + stats.Debuffs;
        Assert.Equal(sum, stats.Bonus);
        Assert.Equal((stats.Base + stats.Bonus).ClampNonNegative(), stats.Effective);
    }

    private static void EndCurrentTurn(Match match)
    {
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(TurnPhase.End, match.Phase);
        Assert.True(match.TryAdvancePhase());
    }

    private static Unit PreparedUnit(int id = 1)
    {
        Unit unit = CreateStandardUnit(id);
        unit.Appoint(CreateGeneral());
        EquipStandard(unit);
        return unit;
    }

    private static Unit CreateStandardUnit(int id = 1)
    {
        return CreateUnit(id, health: 40, attack: 10, defense: 3, movement: 5, accuracy: 5, evasion: 4, critical: 3);
    }

    private static General CreateGeneral()
    {
        return new General(
            new EntityId(90),
            "Commander",
            ownerId: 0,
            mental: 40,
            new GeneralAttributes(Health: 10, Damage: 4, Defense: 2, Accuracy: 1, Evasion: 1, Movement: 2, Critical: 1));
    }

    private static void EquipStandard(Unit unit)
    {
        unit.Equip(new Item(
            "sword",
            "Sword",
            EquipmentSlot.Weapon,
            attackBonus: 6,
            defenseBonus: 0,
            accuracyBonus: 2,
            mentalBonus: 7));
        unit.Equip(new Item(
            "mail",
            "Mail",
            EquipmentSlot.Armor,
            attackBonus: 0,
            defenseBonus: 1,
            healthBonus: 5,
            evasionBonus: 1,
            movementBonus: 1,
            criticalBonus: 1));
    }

    private static Unit CreateUnit(
        int id = 1,
        int health = 40,
        int attack = 10,
        int defense = 3,
        int movement = 5,
        int accuracy = 0,
        int evasion = 0,
        int critical = 0,
        int ownerId = 0)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(health, attack, defense, movement, range: 1, accuracy, evasion, critical),
            ownerId);
    }

    private static EffectDefinition StatEffect(
        string id,
        EffectType type,
        StatId stat,
        int amount,
        int duration = 0,
        ActivationTrigger? activation = null,
        StackingPolicy stacking = StackingPolicy.Stack,
        TerrainType? requiresTerrain = null,
        ModifierLayer layer = ModifierLayer.Unspecified,
        int moraleBonus = 0)
    {
        return new EffectDefinition(
            id,
            id,
            type,
            EffectTrigger.None,
            magnitude: 0,
            duration,
            EffectScaling.None,
            activation,
            stacking: stacking,
            statModifier: new StatModifier(stat, amount)
            {
                Layer = layer,
                RequiresTerrain = requiresTerrain
            },
            moraleBonus: moraleBonus);
    }

    private static EffectDefinition Naval() => TestTerrain.Naval();

    private static Match Battle(GameMap map) => TestMatches.Start(map, terrain: TestTerrain.Library());

    private static TerrainLibrary Library() => TestTerrain.Library();

    private static GameMap Row(params TerrainType[] terrain) => TestMaps.Row(terrain);
}
