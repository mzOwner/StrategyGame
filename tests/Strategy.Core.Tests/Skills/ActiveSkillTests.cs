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

namespace Strategy.Core.Tests.Skills;

public class ActiveSkillTests
{
    [Fact]
    public void Activation_RequiresFullRageThenFiresTheGeneralSkillAndChargesTheUnitSkill()
    {
        Unit caster = Unit(1);
        Unit enemy = Unit(2, ownerId: 1);
        General general = new(new EntityId(90), "Commander", ownerId: 0, mental: 10, level: 20);
        general.Learn(new Skill("edict", "Edict", SkillTarget.SingleEnemy, 6, 1, 0, effect: null, kind: SkillKind.Active));
        caster.Appoint(general);
        caster.Learn(ActiveStrike(cooldownTurns: 3));
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 0)));
        Assert.Equal(1, match.GetRage(caster.Id));

        Assert.False(match.TryUseSkill(caster.Id, "strike", enemy.Id));
        Assert.Equal(1, match.GetRage(caster.Id));
        Assert.Null(match.GetChargedActiveSkill(caster.Id));
        Assert.Equal(40, enemy.Stats.Health);

        caster = Unit(3);
        general = Commander();
        general.Learn(new Skill("edict", "Edict", SkillTarget.SingleEnemy, 6, 1, 0, effect: null, kind: SkillKind.Active));
        caster.Appoint(general);
        caster.Learn(ActiveStrike(cooldownTurns: 3));
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 1)));
        Assert.Equal(5, match.GetRage(caster.Id));
        Assert.True(match.TryUseSkill(caster.Id, "strike", enemy.Id));
        Assert.Equal(0, match.GetRage(caster.Id));
        Assert.Equal("strike", match.GetChargedActiveSkill(caster.Id));
        Assert.Equal(0, match.GetSkillCooldown(caster.Id, "strike"));
        Assert.Equal(34, enemy.Stats.Health);
        Assert.False(match.TryUseSkill(caster.Id, "strike", enemy.Id));
        Assert.Equal(34, enemy.Stats.Health);
    }

    [Fact]
    public void ChargedSkill_IsSpentByTheNextAttack()
    {
        (Match match, Unit caster, Unit enemy) = ChargedBattle();

        Assert.True(match.TryAttack(caster.Id, enemy.Id, out AttackResult result));

        Assert.Null(match.GetChargedActiveSkill(caster.Id));
        Assert.Equal(14, result.Damage.FinalDamage);
        Assert.Equal(20, enemy.Stats.Health);
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(5, match.GetRage(caster.Id));
        Assert.True(match.TryAttack(caster.Id, enemy.Id, out _));
        Assert.Equal(10, enemy.Stats.Health);
    }

    [Fact]
    public void UnusedCharge_IsSpentWhenTheOwnersTurnEnds()
    {
        (Match match, Unit caster, Unit enemy) = ChargedBattle();

        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.Equal("strike", match.GetChargedActiveSkill(caster.Id));
        Assert.True(match.TryAdvancePhase());

        Assert.Null(match.GetChargedActiveSkill(caster.Id));
        Assert.Equal(34, enemy.Stats.Health);
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAdvancePhase());
        Assert.True(match.TryAttack(caster.Id, enemy.Id, out _));
        Assert.Equal(24, enemy.Stats.Health);
    }

    [Fact]
    public void PassiveSkills_ApplyWhenTheUnitEnters()
    {
        Unit caster = Unit(1, defense: 0);
        General general = Commander();
        general.Learn(new Skill(
            "banner",
            "Banner",
            SkillTarget.Self,
            power: 0,
            range: 0,
            cooldownTurns: 0,
            effect: null,
            kind: SkillKind.Passive,
            bonuses: [new StatModifier(StatId.Defense, 3), new StatModifier(StatId.Damage, 2)]));
        caster.Appoint(general);
        caster.Learn(Ward("brace", 5));
        Match match = Battle();

        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0)));

        Assert.Equal(12, match.GetStatBreakdown(caster.Id).Base.Damage);
        Assert.Equal(3, match.GetStatBreakdown(caster.Id).Base.Defense);
        Assert.Equal(8, match.GetCombatPreview(caster.Id).Block);
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(12, match.GetStatBreakdown(caster.Id).Base.Damage);
        Assert.Equal(3, match.GetStatBreakdown(caster.Id).Base.Defense);
        Assert.False(match.TryUseSkill(caster.Id, "brace", caster.Id));
    }

    [Fact]
    public void Loadout_RequiresOneActiveSkillAndThePassiveCount()
    {
        Skill active = new("strike", "Strike", SkillTarget.Self, 0, 0, 0, effect: null, kind: SkillKind.Active);
        Skill[] unitPassives = [Ward("a", 1), Ward("b", 1)];
        SkillLoadout.RequireUnit([active, unitPassives[0], unitPassives[1]], "infantry");

        Skill[] generalPassives = [Ward("p1", 1), Ward("p2", 1), Ward("p3", 1), Ward("p4", 1), Ward("p5", 1)];
        SkillLoadout.RequireGeneral([active, .. generalPassives], "commander");

        Assert.Throws<InvalidDataException>(() => SkillLoadout.RequireUnit([active], "infantry"));
        Assert.Throws<InvalidDataException>(() => SkillLoadout.RequireGeneral([active, generalPassives[0]], "commander"));
    }

    private static (Match Match, Unit Caster, Unit Enemy) ChargedBattle()
    {
        Unit caster = Unit(1);
        Unit enemy = Unit(2, ownerId: 1);
        General general = Commander();
        general.Learn(new Skill("edict", "Edict", SkillTarget.SingleEnemy, 6, 1, 0, effect: null, kind: SkillKind.Active));
        caster.Appoint(general);
        caster.Learn(ActiveStrike());
        Match match = Battle();
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryUseSkill(caster.Id, "strike", enemy.Id));
        Assert.Equal(34, enemy.Stats.Health);
        return (match, caster, enemy);
    }

    private static Skill ActiveStrike(int cooldownTurns = 0)
    {
        return new Skill(
            "strike",
            "Strike",
            SkillTarget.SingleEnemy,
            power: 0,
            range: 1,
            cooldownTurns,
            effect: null,
            kind: SkillKind.Active,
            attackPercent: 140);
    }

    private static Skill Ward(string id, int magnitude)
    {
        return new Skill(
            id,
            id,
            SkillTarget.Self,
            power: 0,
            range: 0,
            cooldownTurns: 0,
            effect: new EffectDefinition(id, id, EffectType.Mitigation, EffectTrigger.None, magnitude, 0, EffectScaling.None),
            kind: SkillKind.Passive);
    }

    private static General Commander()
    {
        return new General(new EntityId(90), "Commander", ownerId: 0, mental: 150, level: 5);
    }

    private static Unit Unit(int id, int ownerId = 0, int defense = 0)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(40, attack: 10, defense, movement: 5, range: 1),
            ownerId);
    }

    private static Match Battle()
    {
        var tiles = new List<MapTile>();
        for (int row = 0; row < 2; row++)
        {
            for (int column = 0; column < 2; column++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(column, row), TerrainType.Plain, 1));
            }
        }

        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, new GameMap("row", "Row", 2, 2, tiles));
    }
}
