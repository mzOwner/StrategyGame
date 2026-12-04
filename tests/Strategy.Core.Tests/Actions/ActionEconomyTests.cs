using Strategy.Core.Actions;
using Strategy.Core.Combat;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Actions;

public class ActionEconomyTests
{
    [Fact]
    public void MoveThenAttack_CompletesNormalActivationWithoutEndingThePlayerTurn()
    {
        (Match match, Unit mover, Unit enemy) = Pair();
        HexCoord step = HexCoord.FromOddR(1, 1);

        Assert.True(match.TryMoveUnit(mover.Id, step));
        Assert.False(match.IsNormalActivationComplete(mover.Id));
        Assert.True(match.HasAttackAction(mover.Id));
        Assert.Equal(2, match.GetRemainingMovement(mover.Id));

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out AttackResult result));
        Assert.Equal(10, result.Damage.FinalDamage);
        Assert.True(match.IsNormalActivationComplete(mover.Id));
        Assert.False(match.HasAttackAction(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void AttackWithoutMovement_ForfeitsTheNormalMove()
    {
        (Match match, Unit mover, Unit enemy) = Pair();
        HexCoord start = mover.Position;

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.Equal(start, mover.Position);
        Assert.Equal(3, match.GetRemainingMovement(mover.Id));
        Assert.True(match.IsNormalActivationComplete(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
        Assert.Equal(start, mover.Position);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void MovementWithoutAttack_LeavesTheAttackAndTheActivationOpen()
    {
        (Match match, Unit mover, _) = Pair();

        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.True(match.HasAttackAction(mover.Id));
        Assert.False(match.IsNormalActivationComplete(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 0)));
        Assert.Equal(2, match.GetRemainingMovement(mover.Id));
    }

    [Fact]
    public void FinishActivation_ForfeitsUnusedNormalActionsAndLeavesOtherUnits()
    {
        (Match match, Unit mover, Unit ally, _) = Trio();

        Assert.True(match.TryFinishActivation(mover.Id));
        Assert.True(match.IsNormalActivationComplete(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.False(match.HasAttackAction(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
        Assert.True(match.HasMovementAction(ally.Id));
        Assert.True(match.HasAttackAction(ally.Id));
        Assert.True(match.TryMoveUnit(ally.Id, HexCoord.FromOddR(0, 0)));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.True(match.TryFinishActivation(mover.Id));
    }

    [Fact]
    public void MovementThenSkill_GrantsAnotherMoveWithoutSpendingTheAttack()
    {
        (Match match, Unit mover, Unit ally, Unit enemy) = Trio();
        ally.Learn(GrantMovement("extra-move", count: 1, survives: false));
        HexCoord first = HexCoord.FromOddR(1, 1);
        HexCoord second = HexCoord.FromOddR(2, 1);

        Assert.True(match.TryMoveUnit(mover.Id, first));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.True(match.TryUseSkill(ally.Id, "extra-move", mover.Id));
        Assert.True(match.HasMovementAction(mover.Id));
        Assert.True(match.HasAttackAction(mover.Id));
        Assert.True(match.HasMovementAction(ally.Id));
        Assert.True(match.HasAttackAction(ally.Id));
        Assert.False(match.IsNormalActivationComplete(mover.Id));

        Assert.True(match.TryMoveUnit(mover.Id, second));
        Assert.Equal(second, mover.Position);
        Assert.Equal(1, match.GetRemainingMovement(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, first));
        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.Equal(30, enemy.Stats.Health);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void MoveAttackAlliedSkillAndBonusMove_ThenFinishAgain()
    {
        (Match match, Unit mover, Unit ally, Unit enemy) = Trio();
        ally.Learn(GrantMovement("reposition", count: 1, survives: true));
        HexCoord opened = HexCoord.FromOddR(1, 1);
        HexCoord bonus = HexCoord.FromOddR(1, 0);

        Assert.True(match.TryMoveUnit(mover.Id, opened));
        Assert.True(match.TryAttack(mover.Id, enemy.Id, out AttackResult result));
        Assert.Equal(10, result.Damage.FinalDamage);
        Assert.True(match.IsNormalActivationComplete(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, bonus));
        Assert.Equal(opened, mover.Position);

        Assert.True(match.TryUseSkill(ally.Id, "reposition", mover.Id));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));
        Assert.Equal(0, match.GetAvailableActions(mover.Id, UnitActionKind.Attack));
        ActionGrant bonusGrant = Assert.Single(match.GetActionGrants(mover.Id), grant => grant.Action == UnitActionKind.Movement);
        Assert.Equal(ActionGrantOrigin.Skill, bonusGrant.Source.Origin);
        Assert.Equal("reposition", bonusGrant.Source.SkillId);
        Assert.Equal(ally.Id, bonusGrant.Source.CasterId);
        Assert.True(bonusGrant.SurvivesNormalCompletion);

        Assert.True(match.TryMoveUnit(mover.Id, bonus));
        Assert.Equal(bonus, mover.Position);
        Assert.Equal(1, match.GetRemainingMovement(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, opened));
        Assert.Equal(30, enemy.Stats.Health);

        Assert.True(match.TryFinishActivation(mover.Id));
        Assert.True(match.HasMovementAction(ally.Id));
        Assert.True(match.HasAttackAction(ally.Id));
        Assert.False(match.IsNormalActivationComplete(ally.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void GrantThatCannotSurviveCompletion_StaysUnavailableAfterTheAttack()
    {
        (Match match, Unit mover, Unit ally, _) = Trio();
        ally.Learn(GrantMovement("late", count: 1, survives: false));

        Assert.True(match.TryAttack(mover.Id, match.FindUnit(new EntityId(2))!.Id, out _));
        Assert.True(match.TryUseSkill(ally.Id, "late", mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.DoesNotContain(match.GetActionGrants(mover.Id), grant => grant.Source.SkillId == "late");
        Assert.False(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
    }

    [Fact]
    public void BonusMovement_IsConsumedOnceAndStillObeysMovementRules()
    {
        GameMap map = Rectangle(3, 2, (column, row) => column == 2 && row == 0 ? TerrainType.Water : TerrainType.Plain);
        Match match = Battle(map);
        Unit mover = CreateUnit(1, attack: 6, defense: 0, movement: 4);
        Unit ally = CreateUnit(3, attack: 1, defense: 0, movement: 2);
        Unit enemy = CreateUnit(2, attack: 1, defense: 0, movement: 2, ownerId: 1);
        Unit blocker = CreateUnit(4, attack: 1, defense: 0, movement: 2, ownerId: 1);
        Assert.True(match.TryPlaceUnit(mover, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryPlaceUnit(blocker, HexCoord.FromOddR(0, 0)));
        ally.Learn(GrantMovement("step", count: 1, survives: true));

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.True(match.TryUseSkill(ally.Id, "step", mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, blocker.Position));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));
        Assert.Equal(4, match.GetRemainingMovement(mover.Id));

        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(2, 0)));
        Assert.Equal(0, match.GetRemainingMovement(mover.Id));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.False(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(2, 1)));
        Assert.Equal(HexCoord.FromOddR(2, 0), mover.Position);
    }

    [Fact]
    public void MultipleGrants_SpendOldestChargesAndSupportABonusAttack()
    {
        (Match match, Unit mover, Unit ally, Unit enemy) = Trio();
        ally.Learn(new Skill(
            "bundle",
            "Bundle",
            SkillTarget.SingleAlly,
            power: 0,
            range: 1,
            cooldownTurns: 0,
            effect: null,
            grants:
            [
                new ActionGrantSpec(UnitActionKind.Movement, 2, survivesNormalCompletion: true, ActionExpiration.NextOwnerTurnStart),
                new ActionGrantSpec(UnitActionKind.Attack, 1, survivesNormalCompletion: true, ActionExpiration.NextOwnerTurnStart)
            ]));

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.True(match.TryUseSkill(ally.Id, "bundle", mover.Id));
        Assert.Equal(2, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Attack));

        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(2, 1)));
        Assert.False(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
        Assert.Equal(HexCoord.FromOddR(2, 1), mover.Position);
        Assert.Equal(1, match.GetRemainingMovement(mover.Id));

        int health = enemy.Stats.Health;
        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.True(enemy.Stats.Health < health);
        Assert.False(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.Equal(0, match.ActivePlayerIndex);
    }

    [Fact]
    public void CurrentOwnerTurnEnd_DropsAnUnusedBonusAndLeavesTheOpponent()
    {
        (Match match, Unit mover, Unit opponent) = Owners();
        mover.Learn(GrantMovement("brief", count: 1, survives: true, expiration: ActionExpiration.CurrentOwnerTurnEnd, target: SkillTarget.Self, range: 0));

        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryUseSkill(mover.Id, "brief", mover.Id));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));

        Advance(match, 3);
        Assert.Equal(1, match.ActivePlayerIndex);
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.False(match.HasAttackAction(mover.Id));
        Assert.Equal(0, match.GetRemainingMovement(mover.Id));
        Assert.True(match.HasMovementAction(opponent.Id));
        Assert.True(match.HasAttackAction(opponent.Id));
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void UnitSkill_WaitsDuringTheWindowAndIsSpentWhenTheWindowEnds()
    {
        (Match match, Unit mover, Unit opponent) = Owners();
        mover.Learn(GrantMovement("until-next", count: 1, survives: true, expiration: ActionExpiration.NextOwnerTurnStart, target: SkillTarget.Self, range: 0));
        opponent.Learn(GrantMovement("kept", count: 1, survives: true, expiration: ActionExpiration.WhenConsumed, target: SkillTarget.Self, range: 0));

        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryUseSkill(mover.Id, "until-next", mover.Id));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));

        Advance(match, 3);
        Assert.Equal(0, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));
        Assert.DoesNotContain(match.GetActionGrants(mover.Id), grant => grant.Source.SkillId == "until-next");
        Assert.True(match.TryMoveUnit(opponent.Id, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryUseSkill(opponent.Id, "kept", opponent.Id));
        Assert.Equal(1, match.GetAvailableActions(opponent.Id, UnitActionKind.Movement));

        Advance(match, 3);
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.False(match.IsNormalActivationComplete(mover.Id));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Attack));
        Assert.Equal(3, match.GetRemainingMovement(mover.Id));
        Assert.Equal(0, match.GetAvailableActions(opponent.Id, UnitActionKind.Movement));
        Assert.DoesNotContain(match.GetActionGrants(opponent.Id), grant => grant.Source.SkillId == "kept");
    }

    [Fact]
    public void UnitSkill_DoesNotRemainBesideTheNextWindowsAllowance()
    {
        (Match match, Unit mover, _) = Owners();
        mover.Learn(GrantMovement("stored", count: 1, survives: true, expiration: ActionExpiration.WhenConsumed, target: SkillTarget.Self, range: 0));

        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryUseSkill(mover.Id, "stored", mover.Id));
        Advance(match, 6);

        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.False(match.IsNormalActivationComplete(mover.Id));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Movement));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Attack));
        Assert.Equal(3, match.GetRemainingMovement(mover.Id));
        Assert.Contains(match.GetActionGrants(mover.Id), grant => grant.Source.Origin == ActionGrantOrigin.NormalAllowance && grant.Action == UnitActionKind.Movement);
        Assert.DoesNotContain(match.GetActionGrants(mover.Id), grant => grant.Source.SkillId == "stored");
    }

    [Fact]
    public void SkillCostCooldownAndOpenActivation_AreIndependentOfTheGrant()
    {
        (Match match, Unit mover, Unit ally, Unit enemy) = Trio();
        ally.Learn(new Skill(
            "priced",
            "Priced",
            SkillTarget.SingleAlly,
            power: 0,
            range: 1,
            cooldownTurns: 1,
            effect: null,
            cost: new SkillCost(movementActions: 1, resource: 2),
            grants: [new ActionGrantSpec(UnitActionKind.Attack, 1, survivesNormalCompletion: true, ActionExpiration.NextOwnerTurnStart)]));
        mover.Learn(GrantMovement("closed", count: 1, survives: true, target: SkillTarget.Self, range: 0, requiresOpenActivation: true));

        Assert.Equal(0, match.GetResource(ally.Id));
        Assert.False(match.TryUseSkill(ally.Id, "priced", mover.Id));
        Assert.True(match.HasMovementAction(ally.Id));
        Assert.Equal(1, match.GetAvailableActions(mover.Id, UnitActionKind.Attack));

        match.SetResource(ally.Id, 1);
        Assert.False(match.TryUseSkill(ally.Id, "priced", mover.Id));
        Assert.Equal(1, match.GetResource(ally.Id));

        match.SetResource(ally.Id, 2);
        Assert.True(match.TryUseSkill(ally.Id, "priced", mover.Id));
        Assert.Equal(0, match.GetResource(ally.Id));
        Assert.Equal(1, match.GetSkillCooldown(ally.Id, "priced"));
        Assert.False(match.HasMovementAction(ally.Id));
        Assert.True(match.HasAttackAction(ally.Id));
        Assert.False(match.IsNormalActivationComplete(ally.Id));
        Assert.Equal(2, match.GetAvailableActions(mover.Id, UnitActionKind.Attack));
        Assert.False(match.TryUseSkill(ally.Id, "priced", mover.Id));
        Assert.Equal(2, match.GetAvailableActions(mover.Id, UnitActionKind.Attack));

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.False(match.TryUseSkill(mover.Id, "closed", mover.Id));
        Assert.Equal(0, match.GetSkillCooldown(mover.Id, "closed"));
        Assert.False(match.HasMovementAction(mover.Id));
        Assert.Equal(TurnPhase.Start, match.Phase);
    }

    [Fact]
    public void Attack_LeavesTheRestOfThePlayersUnitsAvailable()
    {
        (Match match, Unit mover, Unit ally, Unit enemy) = Trio();

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.False(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
        Assert.True(match.HasMovementAction(ally.Id));
        Assert.True(match.HasAttackAction(ally.Id));
        Assert.True(match.TryMoveUnit(ally.Id, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryAttack(ally.Id, enemy.Id, out _));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.False(match.IsComplete);
    }

    private static (Match Match, Unit Mover, Unit Enemy) Pair()
    {
        (Match match, Unit mover, _, Unit enemy) = Trio();
        return (match, mover, enemy);
    }

    private static (Match Match, Unit Mover, Unit Ally, Unit Enemy) Trio()
    {
        Match match = Battle(Rectangle(3, 2));
        Unit mover = CreateUnit(1, attack: 10, defense: 0, movement: 3);
        Unit ally = CreateUnit(3, attack: 10, defense: 0, movement: 3);
        Unit enemy = CreateUnit(2, attack: 1, defense: 0, movement: 3, ownerId: 1);
        Assert.True(match.TryPlaceUnit(mover, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));
        return (match, mover, ally, enemy);
    }

    private static (Match Match, Unit First, Unit Second) Owners()
    {
        Match match = Battle(Rectangle(2, 2));
        Unit first = CreateUnit(1, attack: 4, defense: 0, movement: 3);
        Unit second = CreateUnit(2, attack: 4, defense: 0, movement: 3, ownerId: 1);
        Assert.True(match.TryPlaceUnit(first, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(second, HexCoord.FromOddR(0, 1)));
        return (match, first, second);
    }

    private static Skill GrantMovement(
        string id,
        int count,
        bool survives,
        ActionExpiration expiration = ActionExpiration.NextOwnerTurnStart,
        SkillTarget target = SkillTarget.SingleAlly,
        int range = 1,
        bool requiresOpenActivation = false)
    {
        return new Skill(
            id,
            id,
            target,
            power: 0,
            range: range,
            cooldownTurns: 0,
            effect: null,
            grants: [new ActionGrantSpec(UnitActionKind.Movement, count, survives, expiration)],
            requiresOpenActivation: requiresOpenActivation);
    }

    private static void Advance(Match match, int phases) => TestMatches.Advance(match, phases);

    private static Match Battle(GameMap map) => TestMatches.Start(map);

    private static GameMap Rectangle(int columns, int rows, Func<int, int, TerrainType>? terrain = null)
        => TestMaps.Rectangle(columns, rows, terrain, id: "economy", name: "Economy");

    private static Unit CreateUnit(int id, int attack, int defense, int movement, int ownerId = 0)
        => TestUnits.Create(id, attack: attack, defense: defense, movement: movement, ownerId: ownerId);
}
