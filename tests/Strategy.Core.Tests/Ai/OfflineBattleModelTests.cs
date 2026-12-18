using Strategy.Ai;
using Strategy.Ai.Command;
using Strategy.Ai.Models;
using Strategy.Ai.Orders;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Ai;

public class OfflineBattleModelTests
{
    [Fact]
    public void Complete_TakesTheHillWhenTheNextStaffLineIsClose()
    {
        const string briefing = """
            {
              "phase": "Action",
              "staff": [
                {"kind":"Move","actorId":2,"q":1,"r":0,"score":1100},
                {"kind":"Move","actorId":4,"q":2,"r":1,"score":1000}
              ],
              "tiles": [
                {"q":1,"r":0,"terrain":"Plain"},
                {"q":2,"r":1,"terrain":"Hill"}
              ]
            }
            """;

        string text = new OfflineBattleModel().Complete("commander", briefing);

        Assert.True(ModelOrder.TryRead(text, out AiOrder order));
        Assert.Equal(AiOrderKind.Move, order.Kind);
        Assert.Equal(new EntityId(4), order.ActorId);
        Assert.Equal(new HexCoord(2, 1), order.Destination);
        Assert.Equal(text, new OfflineBattleModel().Complete("commander", briefing));
    }

    [Fact]
    public void Complete_KeepsAKillAheadOfACloseHill()
    {
        const string briefing = """
            {
              "phase": "Action",
              "staff": [
                {"kind":"Attack","actorId":2,"targetId":1,"score":8000},
                {"kind":"Move","actorId":4,"q":2,"r":1,"score":7900}
              ],
              "tiles": [{"q":2,"r":1,"terrain":"Hill"}]
            }
            """;

        Assert.True(ModelOrder.TryRead(new OfflineBattleModel().Complete("commander", briefing), out AiOrder order));
        Assert.Equal(AiOrderKind.Attack, order.Kind);
        Assert.Equal(new EntityId(1), order.TargetId);
    }

    [Fact]
    public void Complete_AdvancesOutsideTheActionPhase()
    {
        string text = new OfflineBattleModel().Complete("commander", """{"phase":"Start"}""");

        Assert.True(ModelOrder.TryRead(text, out AiOrder order));
        Assert.Equal(AiOrderKind.AdvancePhase, order.Kind);
    }

    [Fact]
    public void Complete_StaysSilentWhenTheStaffHasNoLine()
    {
        Assert.Equal("", new OfflineBattleModel().Complete("commander", """{"phase":"Action","staff":[]}"""));
    }

    [Fact]
    public void Step_PlaysTheBriefingOnTheMatch()
    {
        Match match = TestMatches.Start(TestMaps.Row(TerrainType.Plain, TerrainType.Plain), maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 4, ownerId: 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 20, attack: 8, ownerId: 1), HexCoord.FromOddR(1, 0)));
        TestMatches.Advance(match, 4);
        Assert.Equal(TurnPhase.Action, match.Phase);
        int health = match.FindUnit(new EntityId(1))!.Stats.Health;

        Assert.True(new ModelCommander(new OfflineBattleModel()).TryStep(match, 1));

        Unit? struck = match.FindUnit(new EntityId(1));
        Assert.True(struck is null || struck.Stats.Health < health);
    }

    [Fact]
    public void Choose_MatchesTheTacticalOrder()
    {
        Match match = TestMatches.Start(TestMaps.Row(TerrainType.Plain, TerrainType.Plain), maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 4, ownerId: 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 20, attack: 8, ownerId: 1), HexCoord.FromOddR(1, 0)));
        TestMatches.Advance(match, 4);

        AiOrder tactical = new TacticalCommander().Choose(match, 1);
        AiOrder seated = new ModelCommander(new OfflineBattleModel()).Choose(match, 1);

        Assert.Equal(tactical.Kind, seated.Kind);
        Assert.Equal(tactical.ActorId, seated.ActorId);
        Assert.Equal(tactical.TargetId, seated.TargetId);
        Assert.Equal(tactical.Destination, seated.Destination);
        Assert.Equal(tactical.SkillId, seated.SkillId);
    }
}
