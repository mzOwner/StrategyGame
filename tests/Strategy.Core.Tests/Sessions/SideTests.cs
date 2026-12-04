using Strategy.Core.Actions;
using Strategy.Core.Buildings;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Sessions;

public class SideTests
{
    private static readonly BattleSides Allies = BattleSides.Assign([0, 1, 0]);

    [Fact]
    public void Allies_DoNotFightEachOtherAndTheSideWinsWhenItIsTheLastOneStanding()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(6, 4), players: 3, sides: Allies);
        HexCoord firstHex = HexCoord.FromOddR(2, 1);
        HexCoord partnerHex = firstHex.Neighbor(HexDirection.East);
        Unit first = TestUnits.Create(1, health: 30, attack: 40, defense: 0, ownerId: 0);
        Unit partner = TestUnits.Create(2, health: 30, attack: 1, defense: 0, ownerId: 2);
        Unit enemy = TestUnits.Create(3, health: 10, attack: 1, defense: 0, ownerId: 1);
        Unit hunter = TestUnits.Create(4, health: 40, attack: 40, defense: 0, ownerId: 1);
        Unit closer = TestUnits.Create(5, health: 40, attack: 40, defense: 0, ownerId: 1);
        var partnerBase = new Building(new EntityId(10), BuildingKind.Base, 2);
        var enemyBase = new Building(new EntityId(11), BuildingKind.Base, 1);
        Assert.True(match.TryPlaceBuilding(partnerBase, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceBuilding(enemyBase, HexCoord.FromOddR(5, 3)));
        Assert.True(match.TryPlaceUnit(first, firstHex));
        Assert.True(match.TryPlaceUnit(partner, partnerHex));
        Assert.True(match.TryPlaceUnit(hunter, partnerHex.Neighbor(HexDirection.East)));
        Assert.True(match.TryPlaceUnit(closer, firstHex.Neighbor(HexDirection.Northwest)));
        Assert.True(match.TryPlaceUnit(enemy, firstHex.Neighbor(HexDirection.West)));

        Assert.True(match.SameSide(0, 2));
        Assert.False(match.SameSide(0, 1));
        Assert.False(match.TryAttack(first.Id, partner.Id, out _));
        Assert.Equal(30, partner.Stats.Health);
        Assert.False(match.TryDestroyBuilding(first.Id, partnerBase.Id));
        Assert.NotNull(match.FindBuilding(partnerBase.Id));

        Assert.True(match.TryAttack(first.Id, enemy.Id, out _));

        Assert.Null(match.FindUnit(enemy.Id));
        Assert.False(match.IsComplete);
        Assert.Null(match.Winner);
        Assert.False(match.TryAttack(partner.Id, first.Id, out _));

        Assert.True(match.TryAttack(hunter.Id, partner.Id, out _));
        Assert.True(match.TryAttack(closer.Id, first.Id, out _));

        Assert.Null(match.FindUnit(first.Id));
        Assert.Null(match.FindUnit(partner.Id));
        Assert.True(match.IsComplete);
        Assert.Equal(1, match.Winner);
    }

    [Fact]
    public void SharedWindow_LetsBothPlayersActAndDropsWhatTheyLeave()
    {
        Match match = Open();
        Unit first = TestUnits.Create(1, movement: 3, ownerId: 0);
        Unit partner = TestUnits.Create(2, movement: 3, ownerId: 2);
        Unit enemy = TestUnits.Create(3, movement: 3, ownerId: 1);
        Assert.True(match.TryPlaceUnit(first, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(3, 0)));
        Assert.Equal(0, match.ActiveSide);
        Assert.True(match.SideIsActive(0));
        Assert.True(match.SideIsActive(2));
        Assert.False(match.SideIsActive(1));

        Assert.True(match.TryMoveUnit(first.Id, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryMoveUnit(partner.Id, HexCoord.FromOddR(1, 1)));
        Assert.Equal(2, match.GetRemainingMovement(first.Id));
        Assert.Equal(2, match.GetRemainingMovement(partner.Id));
        Assert.True(match.HasAttackAction(first.Id));
        Assert.True(match.HasAttackAction(partner.Id));

        TestMatches.Advance(match, 3);

        Assert.Equal(1, match.ActiveSide);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.False(match.HasMovementAction(first.Id));
        Assert.False(match.HasAttackAction(first.Id));
        Assert.False(match.HasMovementAction(partner.Id));
        Assert.False(match.HasAttackAction(partner.Id));
        Assert.Equal(0, match.GetRemainingMovement(first.Id));
        Assert.Equal(0, match.GetRemainingMovement(partner.Id));
        Assert.Equal(0, match.GetAvailableActions(first.Id, UnitActionKind.Movement));
        Assert.Equal(0, match.GetAvailableActions(partner.Id, UnitActionKind.Attack));
        Assert.True(match.HasMovementAction(enemy.Id));
        Assert.True(match.HasAttackAction(enemy.Id));
        Assert.Equal(3, match.GetRemainingMovement(enemy.Id));

        TestMatches.Advance(match, 3);

        Assert.Equal(0, match.ActiveSide);
        Assert.Equal(2, match.TurnNumber);
        Assert.Equal(1, match.GetAvailableActions(first.Id, UnitActionKind.Movement));
        Assert.Equal(1, match.GetAvailableActions(first.Id, UnitActionKind.Attack));
        Assert.Equal(1, match.GetAvailableActions(partner.Id, UnitActionKind.Movement));
        Assert.Equal(1, match.GetAvailableActions(partner.Id, UnitActionKind.Attack));
        Assert.Equal(3, match.GetRemainingMovement(first.Id));
        Assert.Equal(3, match.GetRemainingMovement(partner.Id));
        Assert.Equal(0, match.GetRemainingMovement(enemy.Id));
        Assert.False(match.HasMovementAction(enemy.Id));
    }

    [Fact]
    public void FallenLead_RetreatsOnlyThatPlayersUnits()
    {
        Match match = Open();
        Unit lead = TestUnits.Create(1, health: 1, ownerId: 0);
        Unit partner = TestUnits.Create(2, ownerId: 2);
        Unit enemy = TestUnits.Create(3, attack: 30, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(10), BuildingKind.Base, 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(lead, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));

        Assert.True(match.TryAttack(enemy.Id, lead.Id, out _));

        Assert.Null(match.FindUnit(lead.Id));
        Assert.False(match.IsRouting(partner.Id));
        Assert.Equal(0, match.GetCombatPreview(partner.Id).Morale);
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void Tower_ShootsTheOtherSideAndLeavesAlliesStanding()
    {
        Match match = Open();
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(1), BuildingKind.Tower, 0), HexCoord.FromOddR(0, 0)));
        Unit partner = TestUnits.Create(2, health: 20, defense: 0, ownerId: 2);
        Unit enemy = TestUnits.Create(3, health: 20, defense: 0, ownerId: 1);
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 0)));

        TestMatches.Advance(match, 3);

        Assert.Equal(20, partner.Stats.Health);
        Assert.Equal(19, enemy.Stats.Health);
    }

    [Fact]
    public void DestroyingASupply_GivesTheMoraleStepToTheWholeSide()
    {
        Match match = Open(maxTurns: 8);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(1), BuildingKind.Supply, 1), HexCoord.FromOddR(1, 0)));
        Unit attacker = TestUnits.Create(2, range: 1);
        Unit partner = TestUnits.Create(3, range: 1, ownerId: 2);
        Assert.True(match.TryPlaceUnit(attacker, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(2, 1)));

        Assert.True(match.TryDestroyBuilding(attacker.Id, new EntityId(1)));

        Assert.Equal(1, match.GetCombatPreview(attacker.Id).Morale);
        Assert.Equal(1, match.GetCombatPreview(partner.Id).Morale);
        Assert.False(match.IsComplete);
    }

    [Fact]
    public void MoraleLaneAndMovementCost_CountTheOtherSide()
    {
        Match match = TestMatches.Start(TestMaps.Rectangle(6, 4), players: 3, enemyAdjacentMovementCost: 20, sides: Allies);
        HexCoord center = HexCoord.FromOddR(2, 2);
        HexCoord step = center.Neighbor(HexDirection.Northeast);
        Unit mover = TestUnits.Create(1, movement: 1);
        Assert.True(match.TryPlaceUnit(mover, center));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, ownerId: 2), center.Neighbor(HexDirection.West)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(3, ownerId: 2), center.Neighbor(HexDirection.East)));

        Assert.Equal(0, match.GetCombatPreview(mover.Id).Morale);
        Assert.Equal(1, match.GetEntryCost(mover.Id, step));
        Assert.Contains(step, match.GetReachableTiles(mover.Id));

        HexCoord pinned = HexCoord.FromOddR(2, 0);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(4), pinned));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(5, ownerId: 1), pinned.Neighbor(HexDirection.West)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(6, ownerId: 1), pinned.Neighbor(HexDirection.East)));
        Assert.Equal(-1, match.GetCombatPreview(new EntityId(4)).Morale);

        HexCoord beside = step.Neighbors().First(neighbor =>
            match.Map.Contains(neighbor) && match.FindUnitAt(neighbor) is null);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(7, ownerId: 1), beside));
        Assert.Equal(21, match.GetEntryCost(mover.Id, step));
        Assert.DoesNotContain(step, match.GetReachableTiles(mover.Id));
    }

    [Fact]
    public void TurnCap_AwardsTheSideWhosePlayersSumToTheGreaterPower()
    {
        Match match = Open(maxTurns: 1);
        Unit first = TestUnits.Create(1, health: 30, attack: 4, defense: 0, ownerId: 0);
        Unit partner = TestUnits.Create(2, health: 30, attack: 4, defense: 0, ownerId: 2);
        Unit enemy = TestUnits.Create(3, health: 40, attack: 10, defense: 1, ownerId: 1);
        Assert.True(match.TryPlaceUnit(first, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(3, 0)));

        Assert.True(match.GetFightingPower(0) < match.GetFightingPower(1));
        Assert.True(match.GetFightingPower(2) < match.GetFightingPower(1));
        Assert.Equal(match.GetFightingPower(0) + match.GetFightingPower(2), match.GetSideFightingPower(0));
        Assert.True(match.GetSideFightingPower(0) > match.GetSideFightingPower(1));

        TestMatches.Advance(match, 6);

        Assert.True(match.IsComplete);
        Assert.Equal(0, match.Winner);
    }

    [Fact]
    public void HiddenUnit_IsVisibleToItsSide()
    {
        Match match = TestMatches.Start(
            TestMaps.Rectangle(3, 2, terrain: (column, row) => column == 0 && row == 0 ? TerrainType.Forest : TerrainType.Plain),
            players: 3,
            sides: Allies);
        Unit hunter = TestUnits.Create(1);
        Unit partner = TestUnits.Create(2, ownerId: 2);
        Unit enemy = TestUnits.Create(3, ownerId: 1);
        Assert.True(match.TryPlaceUnit(hunter, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryAdvancePhase());

        Assert.True(match.TryEnterAmbush(hunter.Id));

        Assert.True(match.IsVisibleTo(hunter.Id, 2));
        Assert.False(match.IsVisibleTo(hunter.Id, 1));
        Assert.False(match.TryAttack(enemy.Id, hunter.Id, out _));
    }

    [Fact]
    public void SkillFocus_TreatsTheSideAsAllies()
    {
        Match match = Open();
        Unit caster = TestUnits.Create(1);
        Unit partner = TestUnits.Create(2, ownerId: 2);
        Unit enemy = TestUnits.Create(3, ownerId: 1);
        caster.Learn(new Skill("aid", "Aid", SkillTarget.SingleAlly, power: 0, range: 1, cooldownTurns: 0, effect: null));
        caster.Learn(new Skill("strike", "Strike", SkillTarget.SingleEnemy, power: 0, range: 1, cooldownTurns: 0, effect: null));
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(0, 1)));

        Assert.True(match.TryUseSkill(caster.Id, "aid", partner.Id));
        Assert.False(match.TryUseSkill(caster.Id, "aid", enemy.Id));
        Assert.True(match.TryUseSkill(caster.Id, "strike", enemy.Id));
        Assert.False(match.TryUseSkill(caster.Id, "strike", partner.Id));
    }

    [Fact]
    public void AllyEffect_ReachesTheOtherPlayerOnTheSide()
    {
        Match match = Open();
        Unit caster = TestUnits.Create(1, health: 40);
        Unit partner = TestUnits.Create(2, health: 40, ownerId: 2);
        Unit enemy = TestUnits.Create(3, health: 40, ownerId: 1);
        caster.ApplyDamage(10);
        partner.ApplyDamage(10);
        enemy.ApplyDamage(10);
        var mend = new EffectDefinition(
            "mend",
            "Mend",
            EffectType.Regeneration,
            EffectTrigger.None,
            magnitude: 4,
            durationTurns: 1,
            EffectScaling.None,
            targetScope: TargetScope.Allies);
        Assert.True(match.TryPlaceUnit(caster, HexCoord.FromOddR(0, 0), [mend]));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));

        TestMatches.Advance(match, 3);

        Assert.Equal(34, caster.Stats.Health);
        Assert.Equal(34, partner.Stats.Health);
        Assert.Equal(30, enemy.Stats.Health);
    }

    private static Match Open(int maxTurns = 4, int enemyAdjacentMovementCost = 0)
    {
        return TestMatches.Start(
            TestMaps.Rectangle(4, 2),
            players: 3,
            maxTurns: maxTurns,
            enemyAdjacentMovementCost: enemyAdjacentMovementCost,
            sides: Allies);
    }
}
