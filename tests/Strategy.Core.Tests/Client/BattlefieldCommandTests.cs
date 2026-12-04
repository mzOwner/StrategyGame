using Strategy.Client.Scenes;
using Strategy.Core.Actions;
using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Client;

public class BattlefieldCommandTests
{
    [Fact]
    public void Click_DuringStart_SelectsInsteadOfMoving()
    {
        (Match match, Unit actor, _) = ActionBattle();
        HexCoord step = HexCoord.FromOddR(1, 1);

        BattlefieldAction action = BattlefieldCommands.Interpret(match, actor.Id, skillIndex: -1, step);

        Assert.Equal(BattlefieldVerb.Select, action.Verb);
        Assert.False(BattlefieldCommands.TryFinish(match, actor.Id));
    }

    [Fact]
    public void Click_DuringAction_MovesAttacksAndThenRejectsNormalActions()
    {
        (Match match, Unit actor, Unit enemy) = ActionBattle();
        Assert.True(match.TryAdvancePhase());
        HexCoord step = HexCoord.FromOddR(1, 1);

        BattlefieldAction move = BattlefieldCommands.Interpret(match, actor.Id, skillIndex: -1, step);
        Assert.Equal(BattlefieldVerb.Move, move.Verb);
        Assert.True(match.TryMoveUnit(actor.Id, step));

        BattlefieldAction attack = BattlefieldCommands.Interpret(match, actor.Id, skillIndex: -1, enemy.Position);
        Assert.Equal(BattlefieldVerb.Attack, attack.Verb);
        Assert.Equal(enemy.Id, attack.TargetId);
        Assert.True(match.TryAttack(actor.Id, enemy.Id, out _));

        BattlefieldAction after = BattlefieldCommands.Interpret(match, actor.Id, skillIndex: -1, HexCoord.FromOddR(1, 0));
        Assert.Equal(BattlefieldVerb.Select, after.Verb);
        Assert.False(match.HasMovementAction(actor.Id));
        Assert.False(match.HasAttackAction(actor.Id));
        Assert.True(match.IsNormalActivationComplete(actor.Id));
        Assert.Equal(TurnPhase.Action, match.Phase);
        Assert.Contains("DONE", BattlefieldCommands.DescribeActions(match, actor, skillIndex: -1));
    }

    [Fact]
    public void ArmedAllySkill_GrantsMovementAfterActivationAndLeavesTheOtherUnit()
    {
        Match match = Battle();
        Unit mover = Unit(1, ownerId: 0);
        Unit ally = Unit(3, ownerId: 0);
        Unit enemy = Unit(2, ownerId: 1);
        ally.Learn(new Skill(
            "aid",
            "Aid",
            SkillTarget.SingleAlly,
            power: 0,
            range: 1,
            cooldownTurns: 0,
            effect: null,
            grants: [new ActionGrantSpec(UnitActionKind.Movement, 1, survivesNormalCompletion: true, ActionExpiration.NextOwnerTurnStart)]));
        Assert.True(match.TryPlaceUnit(mover, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(ally, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryAdvancePhase());

        Assert.True(match.TryAttack(mover.Id, enemy.Id, out _));
        Assert.False(match.HasMovementAction(mover.Id));
        BattlefieldAction skill = BattlefieldCommands.Interpret(match, ally.Id, skillIndex: 0, mover.Position);
        Assert.Equal(BattlefieldVerb.UseSkill, skill.Verb);
        Assert.Equal("aid", skill.SkillId);
        Assert.True(match.TryUseSkill(ally.Id, skill.SkillId!, mover.Id));

        BattlefieldAction bonus = BattlefieldCommands.Interpret(match, mover.Id, skillIndex: -1, HexCoord.FromOddR(1, 1));
        Assert.Equal(BattlefieldVerb.Move, bonus.Verb);
        Assert.True(match.TryMoveUnit(mover.Id, HexCoord.FromOddR(1, 1)));
        Assert.Equal(BattlefieldVerb.Select, BattlefieldCommands.Interpret(match, mover.Id, -1, HexCoord.FromOddR(2, 1)).Verb);
        Assert.True(BattlefieldCommands.CanCommand(match, ally));
        Assert.True(match.HasAttackAction(ally.Id));
        Assert.Equal(0, match.ActivePlayerIndex);
        Assert.Equal(TurnPhase.Action, match.Phase);
    }

    [Fact]
    public void Click_OnEnemySupply_AttacksTheBuilding()
    {
        (Match match, Unit actor, _) = ActionBattle();
        var supply = new Building(new EntityId(8), BuildingKind.Supply, 1);
        Assert.True(match.TryPlaceBuilding(supply, HexCoord.FromOddR(1, 1)));
        Assert.True(match.TryAdvancePhase());

        BattlefieldAction action = BattlefieldCommands.Interpret(match, actor.Id, skillIndex: -1, supply.Position);

        Assert.Equal(BattlefieldVerb.Attack, action.Verb);
        Assert.Equal(supply.Id, action.TargetId);
        Assert.True(match.TryDestroyBuilding(actor.Id, supply.Id));
        Assert.Null(match.FindBuilding(supply.Id));
        Assert.Equal(1, match.GetCombatPreview(actor.Id).Morale);
    }

    [Fact]
    public void Finish_ClosesOnlyThatUnitDuringTheActionPhase()
    {
        (Match match, Unit actor, Unit enemy) = ActionBattle();
        Assert.True(match.TryAdvancePhase());

        Assert.True(BattlefieldCommands.TryFinish(match, actor.Id));
        Assert.True(match.IsNormalActivationComplete(actor.Id));
        Assert.Equal(BattlefieldVerb.Select, BattlefieldCommands.Interpret(match, actor.Id, -1, HexCoord.FromOddR(1, 1)).Verb);
        Assert.True(BattlefieldCommands.CanCommand(match, enemy) == false);
        Assert.Equal(TurnPhase.Action, match.Phase);
    }

    [Fact]
    public void PartnerOnTheActiveSide_StaysWithTheCommander()
    {
        Match match = new(
            new GameRules { MaxPlayers = 3, MaxTurns = 4 },
            Battle().Map,
            sides: BattleSides.Assign([0, 1, 0]));
        Unit actor = Unit(1, ownerId: 0);
        Unit partner = Unit(3, ownerId: 2);
        Unit enemy = Unit(2, ownerId: 1);
        Assert.True(match.TryPlaceUnit(actor, HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(partner, HexCoord.FromOddR(0, 1)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));
        Assert.True(match.TryAdvancePhase());

        Assert.True(BattlefieldCommands.IsPlayerUnit(match, actor));
        Assert.False(BattlefieldCommands.IsPlayerUnit(match, partner));
        Assert.False(BattlefieldCommands.IsPlayerUnit(match, enemy));
        Assert.True(BattlefieldCommands.CanCommand(match, actor));
        Assert.False(BattlefieldCommands.CanCommand(match, partner));
        Assert.False(BattlefieldCommands.CanCommand(match, enemy));
        BattlefieldAction move = BattlefieldCommands.Interpret(match, partner.Id, skillIndex: -1, HexCoord.FromOddR(1, 1));
        Assert.Equal(BattlefieldVerb.Select, move.Verb);
        Assert.False(BattlefieldCommands.TryFinish(match, partner.Id));
    }

    [Fact]
    public void OpponentUnit_CannotBeOrderedOnTheOtherPlayersAction()
    {
        (Match match, Unit actor, Unit enemy) = ActionBattle();
        Assert.True(match.TryAdvancePhase());

        BattlefieldAction action = BattlefieldCommands.Interpret(match, enemy.Id, skillIndex: -1, HexCoord.FromOddR(2, 1));

        Assert.Equal(BattlefieldVerb.Select, action.Verb);
        Assert.False(BattlefieldCommands.TryFinish(match, enemy.Id));
        Assert.True(BattlefieldCommands.CanCommand(match, actor));
    }

    private static (Match Match, Unit Actor, Unit Enemy) ActionBattle()
    {
        Match match = Battle();
        Unit actor = Unit(1, ownerId: 0);
        Unit enemy = Unit(2, ownerId: 1);
        Assert.True(match.TryPlaceUnit(actor, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(enemy, HexCoord.FromOddR(2, 0)));
        return (match, actor, enemy);
    }

    private static Match Battle()
    {
        var tiles = new List<MapTile>();
        for (int column = 0; column < 3; column++)
        {
            for (int row = 0; row < 2; row++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(column, row), TerrainType.Plain, 1, passable: true));
            }
        }

        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 4 }, new GameMap("field", "Field", 3, 2, tiles));
    }

    private static Unit Unit(int id, int ownerId)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(40, attack: 10, defense: 0, movement: 3, range: 1),
            ownerId);
    }
}
