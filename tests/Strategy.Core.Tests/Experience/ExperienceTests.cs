using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Tests.Support;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Experience;

public class ExperienceTests
{
    [Fact]
    public void Defeat_PaysTheStrikingUnitAndItsGeneral()
    {
        (Match match, Unit striker, General general, Unit fallen) = PeerBattle();

        Assert.True(match.TryAttack(striker.Id, fallen.Id, out _));

        Assert.Equal(100, match.GetUnitExperience(striker.Id));
        Assert.Equal(100, match.GetGeneralExperience(general.Id));
        Assert.Equal(0, match.GetUnitExperience(fallen.Id));
        Assert.Equal(10, striker.Level);
        Assert.Equal(10, general.Level);
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void GreaterEnemy_PaysMoreThanAPeer()
    {
        (Match match, Unit striker, General general, Unit fallen) = PeerBattle(enemyUnit: 30, enemyGeneral: 30);

        Assert.True(match.TryAttack(striker.Id, fallen.Id, out _));

        Assert.Equal(1350, match.GetUnitExperience(striker.Id));
        Assert.Equal(1350, match.GetGeneralExperience(general.Id));
    }

    [Fact]
    public void WeakerEnemy_PaysLessThanAPeer()
    {
        (Match match, Unit striker, General general, _) = PeerBattle(strikerUnit: 40, strikerGeneral: 40);

        Assert.True(match.TryAttack(striker.Id, match.FindUnit(new EntityId(2))!.Id, out _));

        Assert.Equal(40, match.GetUnitExperience(striker.Id));
        Assert.Equal(40, match.GetGeneralExperience(general.Id));
    }

    [Fact]
    public void Wound_PaysNothing()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(3, 1));
        Unit striker = Veteran(1, 0, 10, 10, health: 40, attack: 1);
        Unit enemy = Veteran(2, 1, 10, 10, health: 40, attack: 1);
        Assert.True(match.TryPlaceUnit(striker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(striker.Id, enemy.Id, out _));

        Assert.Equal(0, match.GetUnitExperience(striker.Id));
        Assert.Equal(0, match.GetGeneralExperience(striker.General!.Id));
    }

    [Fact]
    public void Counterattack_PaysTheUnitThatStruckBack()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 1));
        Unit striker = Veteran(1, 0, 10, 10, health: 1, attack: 1);
        Unit reserve = Veteran(3, 0, 10, 10);
        Unit defender = Veteran(2, 1, 10, 10, health: 40, attack: 30);
        Assert.True(match.TryPlaceUnit(striker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(reserve, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceUnit(defender, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(striker.Id, defender.Id, out _));

        Assert.Null(match.FindUnit(striker.Id));
        Assert.Equal(0, match.GetUnitExperience(striker.Id));
        Assert.Equal(100, match.GetUnitExperience(defender.Id));
        Assert.Equal(100, match.GetGeneralExperience(defender.General!.Id));
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void Skill_PaysOnceForEachEnemyItDefeats()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(6, 3));
        Unit caster = Veteran(1, 0, 10, 10);
        caster.Learn(new Skill("blast", "Blast", SkillTarget.Area, power: 30, range: 1, cooldownTurns: 0, effect: null));
        Unit first = Veteran(2, 1, 30, 30, health: 5);
        Unit second = Veteran(3, 1, 30, 30, health: 5);
        Unit reserve = Veteran(4, 1, 30, 30);
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryPlaceUnit(first, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(second, HexCoord.FromOddR(2, 1)));
        Assert.True(match.TryPlaceUnit(reserve, HexCoord.FromOddR(5, 2)));

        Assert.True(match.TryUseSkill(caster.Id, "blast", caster.Id));

        Assert.Null(match.FindUnit(first.Id));
        Assert.Null(match.FindUnit(second.Id));
        Assert.NotNull(match.FindUnit(reserve.Id));
        Assert.Equal(2700, match.GetUnitExperience(caster.Id));
        Assert.Equal(2700, match.GetGeneralExperience(caster.General!.Id));
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void Building_PaysFromTheOwnersLevel()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(2, 1));
        var wall = new Building(new EntityId(9), BuildingKind.Wall, 1);
        Unit striker = TestUnits.Create(1, attack: 5, range: 1);
        Assert.True(match.TryPlaceBuilding(wall, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(striker, HexCoord.FromOddR(0, 0)));
        match.SetLevel(1, 10);

        Assert.True(match.TryDestroyBuilding(striker.Id, wall.Id));

        Assert.Equal(45, match.GetUnitExperience(striker.Id));
        Assert.Equal(0, match.GetGeneralExperience(new EntityId(1)));
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void Tower_PaysNoExperience()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 2));
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(9), BuildingKind.Tower, 0), HexCoord.FromOddR(0, 0)));
        Unit ally = TestUnits.Create(1, ownerId: 0);
        Unit near = TestUnits.Create(2, health: 1, defense: 0, ownerId: 1);
        Unit far = TestUnits.Create(3, health: 40, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(near, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(far, HexCoord.FromOddR(3, 0)));

        TestMatches.Advance(match, 3);

        Assert.Null(match.FindUnit(near.Id));
        Assert.NotNull(match.FindUnit(far.Id));
        Assert.Equal(0, match.GetUnitExperience(ally.Id));
        Assert.Equal(0, match.GetUnitExperience(near.Id));
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void Victory_PaysTheSurvivorsTwiceAndKeepsADefeatedUnitsTotal()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(4, 1));
        Unit striker = Veteran(1, 0, 10, 10, attack: 30);
        Unit bystander = Veteran(3, 0, 10, 10);
        Unit fallen = Veteran(2, 1, 10, 10, health: 1);
        Assert.True(match.TryPlaceUnit(striker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(bystander, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceUnit(fallen, HexCoord.FromOddR(1, 0)));

        Assert.True(match.TryAttack(striker.Id, fallen.Id, out _));

        Assert.True(match.IsComplete);
        Assert.Equal(0, match.Winner);
        Assert.Equal(300, match.GetUnitExperience(striker.Id));
        Assert.Equal(300, match.GetGeneralExperience(striker.General!.Id));
        Assert.Equal(200, match.GetUnitExperience(bystander.Id));
        Assert.Equal(0, match.GetUnitExperience(fallen.Id));
    }

    [Fact]
    public void TurnCap_PaysTheSingleResultAndDoublesItForTheWinner()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(3, 1), maxTurns: 1);
        Unit winner = Veteran(1, 0, 10, 10, attack: 1);
        Unit other = Veteran(2, 1, 10, 10, attack: 1);
        Assert.True(match.TryPlaceUnit(winner, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(other, HexCoord.FromOddR(2, 0)));
        match.SetLevel(0, 2);

        TestMatches.Advance(match, 6);

        Assert.True(match.IsComplete);
        Assert.Equal(0, match.Winner);
        Assert.Equal(200, match.GetUnitExperience(winner.Id));
        Assert.Equal(200, match.GetGeneralExperience(winner.General!.Id));
        Assert.Equal(100, match.GetUnitExperience(other.Id));
        Assert.Equal(100, match.GetGeneralExperience(other.General!.Id));
    }

    [Fact]
    public void Withdrawal_KeepsExperienceAlreadyEarnedAndSkipsTheClosingPay()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(6, 2));
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(10), BuildingKind.Base, 0), HexCoord.FromOddR(0, 0)));
        Unit lead = Veteran(1, 0, 10, 10, health: 1);
        Unit ally = Veteran(2, 0, 10, 10);
        Unit killer = Veteran(3, 1, 10, 10, attack: 30);
        Unit reserve = Veteran(4, 1, 10, 10);
        Assert.True(match.TryPlaceUnit(lead, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(killer, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceUnit(reserve, HexCoord.FromOddR(5, 0)));

        Assert.True(match.TryAttack(killer.Id, lead.Id, out _));

        Assert.True(match.IsComplete);
        Assert.Null(match.FindUnit(ally.Id));
        Assert.Equal(0, match.GetUnitExperience(ally.Id));
        Assert.Equal(0, match.GetGeneralExperience(ally.General!.Id));
        Assert.Equal(300, match.GetUnitExperience(killer.Id));
        Assert.Equal(200, match.GetUnitExperience(reserve.Id));
    }

    private static (Match Match, Unit Striker, General General, Unit Fallen) PeerBattle(
        int strikerUnit = 10,
        int strikerGeneral = 10,
        int enemyUnit = 10,
        int enemyGeneral = 10)
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(5, 1));
        Unit striker = Veteran(1, 0, strikerUnit, strikerGeneral, attack: 30);
        Unit reserve = Veteran(3, 0, 1, 1);
        Unit fallen = Veteran(2, 1, enemyUnit, enemyGeneral, health: 1);
        Unit enemyReserve = Veteran(4, 1, 1, 1);
        Assert.True(match.TryPlaceUnit(striker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(reserve, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryPlaceUnit(fallen, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(enemyReserve, HexCoord.FromOddR(4, 0)));
        return (match, striker, striker.General!, fallen);
    }

    private static Unit Veteran(int id, int owner, int unitLevel, int generalLevel, int health = 40, int attack = 5)
    {
        Unit unit = TestUnits.Create(id, health: health, attack: attack, defense: 0, ownerId: owner, level: unitLevel);
        unit.Appoint(new General(new EntityId(100 + id), "Ada", owner, mental: 40, level: generalLevel));
        return unit;
    }
}
