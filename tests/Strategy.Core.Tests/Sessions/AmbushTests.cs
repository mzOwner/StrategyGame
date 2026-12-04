using Strategy.Client.Scenes;
using Strategy.Core.Buildings;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Sessions;

public class AmbushTests
{
    [Fact]
    public void Enter_HidesForTwoRoundsAndRejectsASecondEntry()
    {
        (Match match, Unit hunter, Unit quarry) = ForestBattle();
        ReachAction(match);

        Assert.True(match.TryEnterAmbush(hunter.Id));
        Assert.False(match.TryEnterAmbush(hunter.Id));
        Assert.True(match.IsAmbushing(hunter.Id));
        Assert.Equal(2, match.GetAmbushRounds(hunter.Id));
        Assert.True(match.IsNormalActivationComplete(hunter.Id));
        Assert.True(match.IsVisibleTo(hunter.Id, hunter.OwnerId));
        Assert.False(match.IsVisibleTo(hunter.Id, quarry.OwnerId));
        Assert.Contains("AMBUSH 2", BattlefieldCommands.DescribeActions(match, hunter, skillIndex: -1));

        CompleteRound(match);
        Assert.Equal(1, match.GetAmbushRounds(hunter.Id));
        CompleteRound(match);

        Assert.False(match.IsAmbushing(hunter.Id));
        Assert.Equal(0, match.GetCombatPreview(quarry.Id).Morale);
        Assert.Equal(20, quarry.Stats.Health);
    }

    [Fact]
    public void Enter_RejectsPlainGroundAndAFinishedActivation()
    {
        Match match = CreateMatch();
        Unit hunter = CreateUnit(1, ownerId: 0);
        Assert.True(match.TryPlaceUnit(hunter, HexCoord.FromOddR(0, 0)));
        ReachAction(match);

        Assert.False(match.TryEnterAmbush(hunter.Id));
        Assert.True(match.TryFinishActivation(hunter.Id));
        Assert.False(match.TryEnterAmbush(hunter.Id));
        Assert.False(match.IsAmbushing(hunter.Id));
    }

    [Fact]
    public void Attack_BreaksTheHideAndLowersDefenderMoraleForTwoRounds()
    {
        (Match match, Unit hunter, Unit quarry) = ForestBattle();
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(hunter.Id));
        CompleteRound(match);
        ReachAction(match);

        Assert.True(match.TryAttack(hunter.Id, quarry.Id, out _));

        Assert.False(match.IsAmbushing(hunter.Id));
        Assert.True(match.IsVisibleTo(hunter.Id, quarry.OwnerId));
        Assert.Equal(-1, match.GetCombatPreview(quarry.Id).Morale);
        Assert.Equal(15, quarry.Stats.Health);

        CompleteRound(match);
        Assert.Equal(-1, match.GetCombatPreview(quarry.Id).Morale);
        CompleteRound(match);
        Assert.Equal(0, match.GetCombatPreview(quarry.Id).Morale);
    }

    [Fact]
    public void Attack_FromASecondAmbushDoesNotAddAnotherMoraleStep()
    {
        (Match match, Unit first, Unit second, Unit quarry) = TwoHunters();
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(first.Id));
        Assert.True(match.TryEnterAmbush(second.Id));
        CompleteRound(match);
        ReachAction(match);

        Assert.True(match.TryAttack(first.Id, quarry.Id, out _));
        Assert.True(match.TryAttack(second.Id, quarry.Id, out _));

        Assert.Equal(-1, match.GetCombatPreview(quarry.Id).Morale);
        Assert.False(match.IsAmbushing(first.Id));
        Assert.False(match.IsAmbushing(second.Id));
    }

    [Fact]
    public void HiddenUnit_CannotBeAttackedTargetedOrShot()
    {
        (Match match, Unit hunter, Unit quarry) = ForestBattle();
        HexCoord towerHex = HexCoord.FromOddR(0, 0);
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(9), BuildingKind.Tower, quarry.OwnerId), towerHex));
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(hunter.Id));
        int health = hunter.Stats.Health;

        Assert.False(match.TryAttack(quarry.Id, hunter.Id, out _));
        quarry.Learn(new Skill("spot", "Spot", SkillTarget.SingleEnemy, power: 0, range: 1, cooldownTurns: 0, effect: null));
        Assert.False(match.TryUseSkill(quarry.Id, "spot", hunter.Id));
        AdvanceToPlayer(match, quarry.OwnerId, TurnPhase.Action);

        BattlefieldAction enemyClick = BattlefieldCommands.Interpret(match, quarry.Id, skillIndex: -1, hunter.Position);
        Assert.Equal(BattlefieldVerb.Select, enemyClick.Verb);

        AdvanceToPlayer(match, quarry.OwnerId, TurnPhase.End);
        Assert.True(match.TryAdvancePhase());

        Assert.Equal(health, hunter.Stats.Health);
        Assert.True(match.IsAmbushing(hunter.Id));
    }

    [Fact]
    public void Click_OnAHiddenEnemy_OffersAMove()
    {
        Match match = CreateMatch();
        Unit player = CreateUnit(1, ownerId: 0, movement: 3);
        Unit hidden = CreateUnit(2, ownerId: 1);
        HexCoord cover = HexCoord.FromOddR(1, 0);
        Assert.True(match.TryPlaceUnit(hidden, cover));
        Assert.True(match.TryPlaceUnit(player, HexCoord.FromOddR(2, 0)));
        AdvanceToPlayer(match, hidden.OwnerId, TurnPhase.Action);
        Assert.True(match.TryEnterAmbush(hidden.Id));
        AdvanceToPlayer(match, player.OwnerId, TurnPhase.Action);

        BattlefieldAction click = BattlefieldCommands.Interpret(match, player.Id, skillIndex: -1, cover);

        Assert.Equal(BattlefieldVerb.Move, click.Verb);
        Assert.Equal(player.Id, click.ActorId);
        Assert.Null(click.TargetId);
    }

    [Fact]
    public void AreaSkill_HitsAHiddenUnitThatCannotBeTargeted()
    {
        (Match match, Unit hunter, Unit quarry) = ForestBattle();
        var blastMark = new EffectDefinition(
            "blast-mark",
            "Blast",
            EffectType.Active,
            EffectTrigger.None,
            0,
            2,
            EffectScaling.None,
            ActivationTrigger.RoundEnd,
            moraleBonus: -1);
        quarry.Learn(new Skill("blast", "Blast", SkillTarget.Area, power: 0, range: 1, cooldownTurns: 0, blastMark));
        quarry.Learn(new Skill("spot", "Spot", SkillTarget.SingleEnemy, power: 0, range: 1, cooldownTurns: 0, effect: null));
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(hunter.Id));

        Assert.False(match.TryUseSkill(quarry.Id, "spot", hunter.Id));
        Assert.True(match.TryUseSkill(quarry.Id, "blast", quarry.Id));

        Assert.Equal(-1, match.GetCombatPreview(hunter.Id).Morale);
        Assert.Equal(20, hunter.Stats.Health);
        Assert.True(match.IsAmbushing(hunter.Id));
        Assert.False(match.IsVisibleTo(hunter.Id, quarry.OwnerId));
    }

    [Fact]
    public void MoveAndSkill_LeaveTheHideInPlace()
    {
        (Match match, Unit hunter, Unit quarry) = ForestBattle();
        hunter.Learn(new Skill("mark", "Mark", SkillTarget.SingleEnemy, power: 0, range: 1, cooldownTurns: 0, effect: null));
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(hunter.Id));
        Assert.True(match.TryUseSkill(hunter.Id, "mark", quarry.Id));
        Assert.True(match.IsAmbushing(hunter.Id));
        Assert.Equal(0, match.GetCombatPreview(quarry.Id).Morale);

        CompleteRound(match);
        ReachAction(match);
        Assert.True(match.TryMoveUnit(hunter.Id, HexCoord.FromOddR(1, 1)));
        Assert.True(match.IsAmbushing(hunter.Id));
        Assert.Equal(0, match.GetCombatPreview(quarry.Id).Morale);
    }

    [Fact]
    public void Ambush_PassesThroughEnemyHexesUnlessASkillForbidsIt()
    {
        (Match match, Unit hunter, Unit quarry) = ForestBattle(movement: 2);
        HexCoord beyond = HexCoord.FromOddR(3, 0);
        ReachAction(match);

        Assert.False(match.TryMoveUnit(hunter.Id, beyond));
        Assert.Equal(HexCoord.FromOddR(1, 0), hunter.Position);

        Assert.True(match.TryEnterAmbush(hunter.Id));
        CompleteRound(match);
        ReachAction(match);

        Assert.Contains(beyond, match.GetReachableTiles(hunter.Id));
        Assert.DoesNotContain(quarry.Position, match.GetReachableTiles(hunter.Id));
        Assert.False(match.TryMoveUnit(hunter.Id, quarry.Position));
        Assert.True(match.TryMoveUnit(hunter.Id, beyond));
        Assert.Equal(beyond, hunter.Position);
        Assert.Equal(quarry.Id, match.Map.GetTile(quarry.Position).Occupant);
        Assert.True(match.IsAmbushing(hunter.Id));
    }

    [Fact]
    public void PassageSkill_KeepsEnemyHexesClosedDuringAmbush()
    {
        (Match match, Unit hunter, Unit quarry) = ForestBattle(movement: 2);
        hunter.Learn(new Skill(
            "bulk",
            "Bulk",
            SkillTarget.Self,
            power: 0,
            range: 0,
            cooldownTurns: 0,
            effect: null,
            preventsPassage: true));
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(hunter.Id));
        CompleteRound(match);
        ReachAction(match);

        HexCoord beyond = HexCoord.FromOddR(3, 0);
        Assert.DoesNotContain(beyond, match.GetReachableTiles(hunter.Id));
        Assert.False(match.TryMoveUnit(hunter.Id, beyond));
        Assert.Equal(HexCoord.FromOddR(1, 0), hunter.Position);
        Assert.True(match.IsAmbushing(hunter.Id));
        Assert.Equal(HexCoord.FromOddR(2, 0), quarry.Position);
    }

    [Fact]
    public void SteppingOnAHiddenHex_RevealsTheUnitAndReturnsToThePreviousHex()
    {
        Match match = CreateMatch();
        Unit hunter = CreateUnit(1, ownerId: 0);
        Unit quarry = CreateUnit(2, ownerId: 1, movement: 3);
        HexCoord hidden = HexCoord.FromOddR(1, 0);
        HexCoord start = HexCoord.FromOddR(3, 0);
        HexCoord previous = HexCoord.FromOddR(2, 0);
        HexCoord beyond = HexCoord.FromOddR(0, 0);
        Assert.True(match.TryPlaceUnit(hunter, hidden));
        Assert.True(match.TryPlaceUnit(quarry, start));
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(hunter.Id));
        AdvanceToPlayer(match, quarry.OwnerId, TurnPhase.Action);

        Assert.Contains(hidden, match.GetReachableTiles(quarry.Id));
        Assert.DoesNotContain(beyond, match.GetReachableTiles(quarry.Id));
        Assert.True(match.TryPreviewPath(quarry.Id, hidden, out IReadOnlyList<HexCoord> route));
        Assert.Equal(hidden, route[^1]);
        Assert.True(match.TryMoveUnit(quarry.Id, hidden));

        Assert.Equal(previous, quarry.Position);
        Assert.Equal(quarry.Id, match.Map.GetTile(previous).Occupant);
        Assert.Equal(hidden, hunter.Position);
        Assert.Equal(hunter.Id, match.Map.GetTile(hidden).Occupant);
        Assert.False(match.IsAmbushing(hunter.Id));
        Assert.True(match.IsVisibleTo(hunter.Id, quarry.OwnerId));
        Assert.Equal(-1, match.GetCombatPreview(quarry.Id).Morale);
        Assert.Equal(0, match.GetCombatPreview(hunter.Id).Morale);
    }

    [Fact]
    public void RoutePastAHiddenHex_KeepsGoingAndLeavesTheAmbushHidden()
    {
        Match match = CreateMatch();
        Unit hunter = CreateUnit(1, ownerId: 0);
        Unit quarry = CreateUnit(2, ownerId: 1, movement: 4);
        HexCoord hidden = HexCoord.FromOddR(1, 0);
        HexCoord beyond = HexCoord.FromOddR(0, 0);
        Assert.True(match.TryPlaceUnit(hunter, hidden));
        Assert.True(match.TryPlaceUnit(quarry, HexCoord.FromOddR(3, 0)));
        ReachAction(match);
        Assert.True(match.TryEnterAmbush(hunter.Id));
        AdvanceToPlayer(match, quarry.OwnerId, TurnPhase.Action);

        Assert.True(match.TryMoveUnit(quarry.Id, beyond));

        Assert.Equal(beyond, quarry.Position);
        Assert.True(match.IsAmbushing(hunter.Id));
        Assert.False(match.IsVisibleTo(hunter.Id, quarry.OwnerId));
        Assert.Equal(0, match.GetCombatPreview(quarry.Id).Morale);
    }

    private static void ReachAction(Match match)
    {
        Assert.Equal(TurnPhase.Start, match.Phase);
        Assert.True(match.TryAdvancePhase());
        Assert.Equal(TurnPhase.Action, match.Phase);
    }

    private static void CompleteRound(Match match)
    {
        int round = match.TurnNumber;
        while (match.TurnNumber == round)
        {
            Assert.True(match.TryAdvancePhase());
        }
    }

    private static void AdvanceToPlayer(Match match, int player, TurnPhase phase)
    {
        for (int step = 0; step < 12 && (match.ActivePlayerIndex != player || match.Phase != phase); step++)
        {
            Assert.True(match.TryAdvancePhase());
        }

        Assert.Equal(player, match.ActivePlayerIndex);
        Assert.Equal(phase, match.Phase);
    }

    private static (Match Match, Unit Hunter, Unit Quarry) ForestBattle(int movement = 3)
    {
        Match match = CreateMatch();
        Unit hunter = CreateUnit(1, ownerId: 0, movement: movement);
        Unit quarry = CreateUnit(2, ownerId: 1);
        Assert.True(match.TryPlaceUnit(hunter, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(quarry, HexCoord.FromOddR(2, 0)));
        return (match, hunter, quarry);
    }

    private static (Match Match, Unit First, Unit Second, Unit Quarry) TwoHunters()
    {
        Match match = CreateMatch();
        Unit first = CreateUnit(1, ownerId: 0);
        Unit second = CreateUnit(3, ownerId: 0);
        Unit quarry = CreateUnit(2, ownerId: 1, attack: 1, defense: 8);
        Assert.True(match.TryPlaceUnit(first, HexCoord.FromOddR(1, 0)));
        Assert.True(match.TryPlaceUnit(second, HexCoord.FromOddR(2, 1)));
        Assert.True(match.TryPlaceUnit(quarry, HexCoord.FromOddR(2, 0)));
        return (match, first, second, quarry);
    }

    private static Match CreateMatch()
    {
        HexCoord firstForest = HexCoord.FromOddR(1, 0);
        HexCoord secondForest = HexCoord.FromOddR(2, 1);
        var tiles = new List<MapTile>(16);
        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                HexCoord position = HexCoord.FromOddR(column, row);
                TerrainType terrain = position == firstForest || position == secondForest
                    ? TerrainType.Forest
                    : TerrainType.Plain;
                tiles.Add(new MapTile(position, terrain, 1));
            }
        }

        return new Match(new GameRules { MaxPlayers = 2, MaxTurns = 10 }, new GameMap("test", "Test", 4, 4, tiles));
    }

    private static Unit CreateUnit(int id, int ownerId, int attack = 5, int defense = 1, int movement = 3)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(20, attack, defense, movement, range: 1),
            ownerId);
    }
}
