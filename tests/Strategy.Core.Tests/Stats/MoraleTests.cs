using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Stats;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Stats;

public class MoraleTests
{
    [Fact]
    public void Rank_ClampsContributionsOntoTheLadder()
    {
        Assert.Equal(0, MoraleRank.FromTotal(0).Value);
        Assert.Equal(MoraleRank.Maximum, MoraleRank.FromTotal(6).Value);
        Assert.Equal(MoraleRank.Minimum, MoraleRank.FromTotal(-5).Value);
        Assert.True(MoraleRank.FromTotal(MoraleRank.Maximum).ResistsDebuffs);
        Assert.True(MoraleRank.FromTotal(MoraleRank.Minimum).IsStunned);
        Assert.False(MoraleRank.FromTotal(1).ResistsDebuffs);
        Assert.False(MoraleRank.FromTotal(-2).IsStunned);
        Assert.Throws<ArgumentOutOfRangeException>(() => new MoraleRank(3));
    }

    [Fact]
    public void Rank_TakesAPercentageOfCurrentStatsIncludingMental()
    {
        var current = new StatVector(100, 100, 100, 100, 100, 100, 40);

        Assert.Equal(2, new MoraleRank(1).Percent);
        Assert.Equal(-5, new MoraleRank(-2).Percent);
        Assert.Equal(-8, new MoraleRank(-3).Percent);
        Assert.Equal(5, new MoraleRank(2).Percent);

        StatVector up = new MoraleRank(1).Shift(current);
        StatVector down = new MoraleRank(-2).Shift(current);
        StatVector stunned = new MoraleRank(-3).Shift(current);

        Assert.Equal(2, up.Damage);
        Assert.Equal(2, up.Defense);
        Assert.Equal(2, up.Accuracy);
        Assert.Equal(2, up.Evasion);
        Assert.Equal(2, up.Movement);
        Assert.Equal(2, up.Critical);
        Assert.Equal(1, up.Mental);
        Assert.Equal(-5, down.Damage);
        Assert.Equal(-5, down.Movement);
        Assert.Equal(-2, down.Mental);
        Assert.Equal(-8, stunned.Damage);
        StatVector small = new MoraleRank(1).Shift(new StatVector(10, 0, 0, 0, 0, 0, 0));
        Assert.Equal(1, small.Damage);
        Assert.Equal(1, small.Defense);
        Assert.Equal(1, small.Accuracy);
        Assert.Equal(1, small.Evasion);
        Assert.Equal(1, small.Movement);
        Assert.Equal(1, small.Critical);
        Assert.Equal(1, small.Mental);
        Assert.Equal(-1, new MoraleRank(-2).Shift(new StatVector(10, 0, 0, 0, 0, 0, 0)).Damage);
        Assert.Equal(1, new MoraleRank(1).Shift(new StatVector(25, 0, 0, 0, 0, 0, 0)).Damage);
    }

    [Fact]
    public void StepsUp_AddStatsAndStepsDown_RemoveThem()
    {
        Unit lifted = CreateUnit(1, attack: 100, defense: 50, movement: 100);
        Unit shaken = CreateUnit(2, attack: 100, defense: 50, movement: 100);
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(lifted, HexCoord.FromOddR(0, 0), [MoraleShift("lifted", 1)]));
        Assert.True(match.TryPlaceUnit(shaken, HexCoord.FromOddR(1, 0), [MoraleShift("shaken", -2)]));

        StatBreakdown up = match.GetStatBreakdown(lifted.Id);
        StatBreakdown down = match.GetStatBreakdown(shaken.Id);

        Assert.Equal(1, up.MoraleScore);
        Assert.Equal(102, up.Effective.Damage);
        Assert.Equal(51, up.Effective.Defense);
        Assert.Equal(102, up.Effective.Movement);
        Assert.Equal(40, up.MaximumHp);
        Assert.Equal(-2, down.MoraleScore);
        Assert.Equal(95, down.Effective.Damage);
        Assert.Equal(47, down.Effective.Defense);
        Assert.Equal(95, down.Effective.Movement);
        Assert.Equal(1, up.Morale.Mental);
        Assert.Equal(0, match.GetCombatPreview(lifted.Id).Rage);
        Assert.True(match.TryMoveUnit(shaken.Id, HexCoord.FromOddR(2, 0)));
    }

    [Fact]
    public void Percentage_UsesBaseStats()
    {
        Unit unit = CreateUnit(1, attack: 100, defense: 0, movement: 5);
        var library = new TerrainLibrary();
        library.Set(new TerrainDefinition(TerrainType.Hill, 1, passable: true, outgoingDamage: 5));
        var hill = new MapTile(HexCoord.FromOddR(0, 0), TerrainType.Hill, movementCost: 1, passable: true);
        Match match = new Match(
            new GameRules { MaxPlayers = 2, MaxTurns = 4 },
            new GameMap("hill", "Hill", 1, 1, [hill]),
            library);
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [MoraleShift("lifted", 1), Buff("valor", 40)]));

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(3, stats.Terrain.Damage);
        Assert.Equal(40, stats.Buffs.Damage);
        Assert.Equal(2, stats.Morale.Damage);
        Assert.Equal(145, stats.Effective.Damage);
    }

    [Fact]
    public void Total_PassesTheCapWhileEffectsStayAtTheCap()
    {
        Unit overflowing = CreateUnit(1, attack: 100, defense: 100, movement: 5);
        Unit capped = CreateUnit(2, attack: 100, defense: 100, movement: 5);
        Unit sinking = CreateUnit(3, attack: 100, defense: 100, movement: 5);
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(overflowing, HexCoord.FromOddR(0, 0), [MoraleShift("rally", 4), Debuff("exposed", -10)]));
        Assert.True(match.TryPlaceUnit(capped, HexCoord.FromOddR(1, 0), [MoraleShift("steady", 2)]));
        Assert.True(match.TryPlaceUnit(sinking, HexCoord.FromOddR(2, 0), [MoraleShift("broken", -5)]));

        StatBreakdown high = match.GetStatBreakdown(overflowing.Id);
        StatBreakdown top = match.GetStatBreakdown(capped.Id);
        StatBreakdown low = match.GetStatBreakdown(sinking.Id);

        Assert.Equal(4, high.MoraleScore);
        Assert.Equal(2, top.MoraleScore);
        Assert.Equal(105, high.Effective.Damage);
        Assert.Equal(105, top.Effective.Damage);
        Assert.Equal(0, high.Debuffs.Damage);
        Assert.Equal(-5, low.MoraleScore);
        Assert.Equal(92, low.Effective.Damage);
        Assert.False(match.TryMoveUnit(sinking.Id, HexCoord.FromOddR(3, 0)));
        Assert.True(match.TryMoveUnit(overflowing.Id, HexCoord.FromOddR(0, 1)));
    }

    [Fact]
    public void Contributions_SumBeforeTheyClamp()
    {
        Unit unit = CreateUnit(1, attack: 100);
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [MoraleShift("hope", 2), MoraleShift("fear", -3)]));

        Assert.Equal(-1, match.GetStatBreakdown(unit.Id).MoraleScore);
        Assert.Equal(98, match.GetStatBreakdown(unit.Id).Effective.Damage);
    }

    [Fact]
    public void ThreeDown_StunsTheUnitUntilTheRankRises()
    {
        Unit stunned = CreateUnit(1, attack: 10, defense: 3);
        Unit neighbor = CreateUnit(2, attack: 10, defense: 0);
        var spark = new Skill("spark", "Spark", SkillTarget.Self, power: 0, range: 0, cooldownTurns: 1, effect: null);
        stunned.Learn(spark);
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(stunned, HexCoord.FromOddR(0, 0), [MoraleShift("broken", -5, duration: 1)]));
        Assert.True(match.TryPlaceUnit(neighbor, HexCoord.FromOddR(1, 0)));

        Assert.Equal(-5, match.GetStatBreakdown(stunned.Id).MoraleScore);
        Assert.Equal(-1, match.GetStatBreakdown(stunned.Id).Morale.Damage);
        Assert.Equal(9, match.GetCombatPreview(stunned.Id).Attack);
        Assert.Equal(2, match.GetCombatPreview(stunned.Id).Block);
        Assert.False(match.TryMoveUnit(stunned.Id, stunned.Position));
        Assert.False(match.TryMoveUnit(stunned.Id, HexCoord.FromOddR(2, 0)));
        Assert.Empty(match.GetReachableTiles(stunned.Id));
        Assert.False(match.TryPreviewPath(stunned.Id, HexCoord.FromOddR(2, 0), out _));
        Assert.False(match.HasMovementAction(stunned.Id));
        Assert.False(match.HasAttackAction(stunned.Id));
        Assert.False(match.TryAttack(stunned.Id, neighbor.Id, out _));
        Assert.Equal(40, neighbor.Stats.Health);
        Assert.False(match.TryUseSkill(stunned.Id, "spark", stunned.Id));
        Assert.Equal(0, match.GetSkillCooldown(stunned.Id, "spark"));
        Assert.False(match.TryFinishActivation(stunned.Id));
        Assert.False(match.IsNormalActivationComplete(stunned.Id));

        Assert.True(match.TryAttack(neighbor.Id, stunned.Id, out AttackResult result));
        Assert.Equal(8, result.Damage.FinalDamage);
        Assert.Equal(32, stunned.Stats.Health);

        AdvancePastPlayerTurnEnd(match);
        Assert.Equal(0, match.GetStatBreakdown(stunned.Id).MoraleScore);
        Assert.True(match.TryMoveUnit(stunned.Id, HexCoord.FromOddR(0, 1)));
        Assert.Equal(HexCoord.FromOddR(0, 1), stunned.Position);
    }

    [Fact]
    public void TwoUp_ResistsDebuffsWhileTheRankHolds()
    {
        Unit guarded = CreateUnit(1, attack: 10, defense: 6);
        Unit open = CreateUnit(2, attack: 10, defense: 6);
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(
            guarded,
            HexCoord.FromOddR(0, 0),
            [MoraleShift("steady", 4), Buff("valor", 6), Debuff("exposed", -5), Burn()]));
        Assert.True(match.TryPlaceUnit(open, HexCoord.FromOddR(1, 0), [Debuff("exposed", -5), Burn()]));

        StatBreakdown before = match.GetStatBreakdown(guarded.Id);
        Assert.Equal(4, before.MoraleScore);
        Assert.Equal(6, before.Buffs.Damage);
        Assert.Equal(0, before.Debuffs.Damage);
        Assert.Equal(17, before.Effective.Damage);
        Assert.Equal(7, before.Effective.Defense);
        Assert.Equal(-5, match.GetStatBreakdown(open.Id).Debuffs.Damage);
        Assert.Equal(5, match.GetStatBreakdown(open.Id).Effective.Damage);

        AdvancePastPlayerTurnEnd(match);

        Assert.Equal(40, guarded.Stats.Health);
        Assert.Equal(36, open.Stats.Health);
        Assert.Equal(0, match.GetStatBreakdown(guarded.Id).Debuffs.Damage);
    }

    [Fact]
    public void Debuff_ReturnsWhenMoraleFallsBelowTheTopRank()
    {
        Unit unit = CreateUnit(1, defense: 40);
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(0, 0), [MoraleShift("steady", 2, duration: 1), Debuff("exposed", -4, StatId.Defense)]));

        Assert.Equal(42, match.GetStatBreakdown(unit.Id).Effective.Defense);
        Assert.Equal(0, match.GetStatBreakdown(unit.Id).Debuffs.Defense);

        AdvancePastPlayerTurnEnd(match);

        StatBreakdown after = match.GetStatBreakdown(unit.Id);
        Assert.Equal(0, after.MoraleScore);
        Assert.Equal(-4, after.Debuffs.Defense);
        Assert.Equal(36, after.Effective.Defense);
    }

    private static void AdvancePastPlayerTurnEnd(Match match)
    {
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(TurnPhase.End, match.Phase);
        Assert.True(match.TryAdvancePhase());
    }

    private static EffectDefinition MoraleShift(string id, int steps, int duration = 0)
    {
        return new EffectDefinition(
            id,
            id,
            EffectType.Active,
            EffectTrigger.None,
            magnitude: 0,
            duration,
            EffectScaling.None,
            activation: duration > 0 ? ActivationTrigger.PlayerTurnEnd : null,
            moraleBonus: steps);
    }

    private static EffectDefinition Buff(string id, int amount)
    {
        return new EffectDefinition(
            id,
            id,
            EffectType.Active,
            EffectTrigger.None,
            magnitude: 0,
            durationTurns: 0,
            EffectScaling.None,
            statModifier: new StatModifier(StatId.Damage, amount));
    }

    private static EffectDefinition Debuff(string id, int amount, StatId stat = StatId.Damage)
    {
        return new EffectDefinition(
            id,
            id,
            EffectType.Active,
            EffectTrigger.None,
            magnitude: 0,
            durationTurns: 0,
            EffectScaling.None,
            statModifier: new StatModifier(stat, amount));
    }

    private static EffectDefinition Burn()
    {
        return new EffectDefinition(
            "burn",
            "Burn",
            EffectType.DamageOverTime,
            EffectTrigger.None,
            magnitude: 4,
            durationTurns: 1,
            EffectScaling.None);
    }

    [Fact]
    public void Lane_LowersMoraleByOneAndIsNotADebuff()
    {
        Unit unit = CreateUnit(1, attack: 100, defense: 0);
        Unit east = CreateUnit(2, attack: 1, defense: 0, ownerId: 1);
        Unit west = CreateUnit(3, attack: 1, defense: 0, ownerId: 1);
        Match match = Field();
        HexCoord center = HexCoord.FromOddR(2, 2);
        Assert.True(match.TryPlaceUnit(unit, center, [MoraleShift("steady", 2), Debuff("exposed", -5)]));
        Assert.True(match.TryPlaceUnit(east, center.Neighbor(HexDirection.East)));
        Assert.True(match.TryPlaceUnit(west, center.Neighbor(HexDirection.West)));

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(1, stats.MoraleScore);
        Assert.Equal(2, stats.Morale.Damage);
        Assert.Equal(-5, stats.Debuffs.Damage);
        Assert.Equal(0, stats.Debuffs.Defense);
        Assert.Equal(97, match.GetCombatPreview(unit.Id).Attack);
        Assert.True(match.TryAttack(unit.Id, east.Id, out AttackResult result));
        Assert.Equal(97, result.Damage.IncomingDamage);
    }

    [Fact]
    public void LanePenalty_StaysOneStepWhenASecondLaneIsPinched()
    {
        HexCoord center = HexCoord.FromOddR(2, 2);
        Match match = Field();
        Unit unit = CreateUnit(1, attack: 100);
        Assert.True(match.TryPlaceUnit(unit, center));
        HexDirection[] pinched =
        [
            HexDirection.East,
            HexDirection.West,
            HexDirection.Northeast,
            HexDirection.Southwest
        ];
        int id = 2;
        foreach (HexDirection direction in pinched)
        {
            Assert.True(match.TryPlaceUnit(CreateUnit(id, ownerId: 1), center.Neighbor(direction)));
            id++;
        }

        Assert.Equal(-1, match.GetStatBreakdown(unit.Id).MoraleScore);
    }

    [Fact]
    public void AdjacentEnemies_OnDifferentLanes_LeaveMoraleUnchanged()
    {
        Unit unit = CreateUnit(1, attack: 100);
        Unit east = CreateUnit(2, ownerId: 1);
        Unit northeast = CreateUnit(3, ownerId: 1);
        Match match = Field();
        HexCoord center = HexCoord.FromOddR(2, 2);
        Assert.True(match.TryPlaceUnit(unit, center));
        Assert.True(match.TryPlaceUnit(east, center.Neighbor(HexDirection.East)));
        Assert.True(match.TryPlaceUnit(northeast, center.Neighbor(HexDirection.Northeast)));

        Assert.Equal(0, match.GetStatBreakdown(unit.Id).MoraleScore);
        Assert.Equal(0, match.GetStatBreakdown(unit.Id).Debuffs.Damage);
    }

    [Fact]
    public void Surrounded_LowersMoraleByTwoAndStillCountsAtTheResistRank()
    {
        Unit unit = CreateUnit(1, attack: 100);
        Match match = Field();
        HexCoord center = HexCoord.FromOddR(2, 2);
        Assert.True(match.TryPlaceUnit(unit, center, [MoraleShift("rally", 4), Debuff("exposed", -5)]));
        int id = 2;
        foreach (HexDirection direction in Enum.GetValues<HexDirection>())
        {
            Assert.True(match.TryPlaceUnit(CreateUnit(id, ownerId: 1), center.Neighbor(direction)));
            id++;
        }

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(2, stats.MoraleScore);
        Assert.Equal(0, stats.Debuffs.Damage);
        Assert.Equal(5, stats.Morale.Damage);
        Assert.Equal(105, stats.Effective.Damage);
    }

    [Fact]
    public void Mountain_DoesNotCountAsAnEnemyOnALane()
    {
        HexCoord center = HexCoord.FromOddR(2, 2);
        HexCoord west = center.Neighbor(HexDirection.West);
        Match match = Field(hex => hex == west ? TerrainType.Mountain : TerrainType.Plain);
        Unit unit = CreateUnit(1, attack: 100);
        Assert.True(match.TryPlaceUnit(unit, center, [MoraleShift("steady", 2)]));
        Assert.True(match.TryPlaceUnit(CreateUnit(2, ownerId: 1), center.Neighbor(HexDirection.East)));

        Assert.Equal(2, match.GetStatBreakdown(unit.Id).MoraleScore);
    }

    [Fact]
    public void MountainsAndEnemies_SurroundForTwoMoraleDown()
    {
        HexCoord center = HexCoord.FromOddR(2, 2);
        HexDirection[] mountains = [HexDirection.East, HexDirection.Northeast, HexDirection.Northwest];
        HexDirection[] enemies = [HexDirection.West, HexDirection.Southwest, HexDirection.Southeast];
        Match match = Field(hex => mountains.Any(direction => hex == center.Neighbor(direction))
            ? TerrainType.Mountain
            : TerrainType.Plain);
        Unit unit = CreateUnit(1, attack: 100);
        Assert.True(match.TryPlaceUnit(unit, center, [MoraleShift("steady", 2), Debuff("exposed", -5)]));
        int id = 2;
        foreach (HexDirection direction in enemies)
        {
            Assert.True(match.TryPlaceUnit(CreateUnit(id, ownerId: 1), center.Neighbor(direction)));
            id++;
        }

        StatBreakdown stats = match.GetStatBreakdown(unit.Id);

        Assert.Equal(0, stats.MoraleScore);
        Assert.Equal(-5, stats.Debuffs.Damage);
    }

    [Fact]
    public void OpenHex_BreaksARingOfMountainsAndEnemies()
    {
        HexCoord center = HexCoord.FromOddR(2, 2);
        HexDirection[] mountains = [HexDirection.East, HexDirection.Northeast, HexDirection.Northwest, HexDirection.West, HexDirection.Southwest];
        Match match = Field(hex => mountains.Any(direction => hex == center.Neighbor(direction))
            ? TerrainType.Mountain
            : TerrainType.Plain);
        Unit unit = CreateUnit(1);
        Assert.True(match.TryPlaceUnit(unit, center));

        Assert.Equal(0, match.GetStatBreakdown(unit.Id).MoraleScore);
    }

    private static Unit CreateUnit(int id, int attack = 10, int defense = 3, int movement = 5, int ownerId = 0)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(40, attack, defense, movement, range: 1),
            ownerId);
    }

    private static Match Field(Func<HexCoord, TerrainType>? terrain = null)
    {
        var tiles = new List<MapTile>();
        for (int row = 0; row < 5; row++)
        {
            for (int column = 0; column < 5; column++)
            {
                HexCoord position = HexCoord.FromOddR(column, row);
                TerrainType type = terrain?.Invoke(position) ?? TerrainType.Plain;
                tiles.Add(new MapTile(position, type, movementCost: 1, passable: type != TerrainType.Mountain));
            }
        }

        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, new GameMap("field", "Field", 5, 5, tiles));
    }

    private static Match Battle()
    {
        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, BattleMap());
    }

    private static GameMap BattleMap()
    {
        var tiles = new List<MapTile>();
        for (int row = 0; row < 2; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(column, row), TerrainType.Plain, movementCost: 1, passable: true));
            }
        }

        return new GameMap("row", "Row", 4, 2, tiles);
    }
}
