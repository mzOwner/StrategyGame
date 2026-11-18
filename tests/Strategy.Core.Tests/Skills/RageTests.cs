using Strategy.Core.Combat;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Skills;

public class RageTests
{
    [Fact]
    public void RageFill_GrowsWithMentalAndNeverRoundsAPositiveMentalToZero()
    {
        Assert.Equal(0, CombatFormulas.RageFill(0));
        Assert.Equal(1, CombatFormulas.RageFill(10));
        Assert.Equal(90, CombatFormulas.RageFill(150));
        Assert.True(CombatFormulas.RageFill(150) > CombatFormulas.RageFill(20));
    }

    [Fact]
    public void Capacity_IsTheGeneralsLevelAndHighMentalFillsItFaster()
    {
        Unit swift = Unit(1, ownerId: 0);
        Unit slow = Unit(2, ownerId: 0);
        swift.Appoint(Commander(mental: 150, level: 20));
        slow.Appoint(Commander(mental: 10, level: 20, id: 91));
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(swift, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(slow, HexCoord.FromOddR(1, 0)));

        Assert.Equal(20, match.GetRageCapacity(swift.Id));
        Assert.Equal(20, match.GetRage(swift.Id));
        Assert.Equal(1, match.GetRage(slow.Id));
        Assert.Equal(20, match.GetCombatPreview(swift.Id).RageCapacity);
        Assert.Equal(20, match.GetCombatPreview(swift.Id).Rage);
    }

    [Fact]
    public void ActiveSkill_RequiresFullRageAndEmptiesIt()
    {
        Unit caster = Unit(1, ownerId: 0);
        Unit enemy = Unit(2, health: 40, ownerId: 1);
        Unit ally = Unit(3, health: 40, ownerId: 0);
        caster.Appoint(Commander(mental: 150, level: 5));
        caster.Learn(new Skill("strike", "Strike", SkillTarget.SingleEnemy, 10, 1, 0, effect: null));
        caster.Learn(new Skill("mend", "Mend", SkillTarget.SingleAlly, 4, 1, 0, effect: null));
        caster.Learn(new Skill("aid", "Aid", SkillTarget.SingleAlly, 0, 1, 0, effect: null));
        ally.ApplyDamage(10);
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));
        Assert.Equal(5, match.GetRage(caster.Id));

        Assert.True(match.TryUseSkill(caster.Id, "aid", ally.Id));
        Assert.Equal(5, match.GetRage(caster.Id));
        Assert.Equal(30, ally.Stats.Health);

        Assert.True(match.TryUseSkill(caster.Id, "strike", enemy.Id));
        Assert.Equal(0, match.GetRage(caster.Id));
        Assert.Equal(30, enemy.Stats.Health);
        Assert.False(match.TryUseSkill(caster.Id, "mend", ally.Id));
        Assert.Equal(30, ally.Stats.Health);

        AdvanceToOwnersNextTurn(match);
        Assert.Equal(5, match.GetRage(caster.Id));
        Assert.True(match.TryUseSkill(caster.Id, "mend", ally.Id));
        Assert.Equal(34, ally.Stats.Health);
        Assert.Equal(0, match.GetRage(caster.Id));
    }

    [Fact]
    public void ActiveSkill_WithoutAGeneralNeverFills()
    {
        Unit caster = Unit(1, ownerId: 0);
        Unit enemy = Unit(2, ownerId: 1);
        caster.Learn(new Skill("strike", "Strike", SkillTarget.SingleEnemy, 10, 1, 0, effect: null));
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 0)));

        Assert.Equal(0, match.GetRageCapacity(caster.Id));
        Assert.False(match.TryUseSkill(caster.Id, "strike", enemy.Id));
        Assert.Equal(40, enemy.Stats.Health);
    }

    private static void AdvanceToOwnersNextTurn(Match match)
    {
        Assert.Equal(TurnPhase.Start, match.Phase);
        for (int step = 0; step < 6; step++)
        {
            Assert.True(match.TryAdvancePhase());
        }

        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    private static General Commander(int mental, int level, int id = 90)
    {
        return new General(new EntityId(id), "Commander", ownerId: 0, mental, level: level);
    }

    private static Unit Unit(int id, int health = 40, int ownerId = 0)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(health, attack: 10, defense: 0, movement: 5, range: 1),
            ownerId);
    }

    private static Match Battle()
    {
        var tiles = new List<MapTile>();
        for (int row = 0; row < 2; row++)
        {
            for (int column = 0; column < 2; column++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(column, row), TerrainType.Plain, movementCost: 1, passable: true));
            }
        }

        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, new GameMap("row", "Row", 2, 2, tiles));
    }
}
