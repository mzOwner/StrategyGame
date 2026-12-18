using Strategy.Ai;
using Strategy.Ai.Command;
using Strategy.Ai.Orders;
using Strategy.Client.Battlefield;
using Strategy.Core.Sessions;

namespace Strategy.Core.Tests.Client;

public class BattlefieldSessionTests
{
    [Fact]
    public void Open_CombinesTheAuthoredMapForcesAndRules()
    {
        BattlefieldSession session = BattlefieldSession.Open(Path.Combine(AppContext.BaseDirectory, "Data"));

        Assert.Null(session.LoadError);
        Assert.Equal("Open Plains", session.Match.Map.Name);
        Assert.Equal(3, session.Placed.Count);
        Assert.Equal(5, session.Match.Buildings.Count);
        Assert.Equal(3, session.Match.Units.Count);
        Assert.False(session.Match.IsComplete);
        Assert.False(session.Multiplayer);
        Assert.False(session.ActiveSideIsAutomated);
        var infantry = session.Placed.First(placed => placed.OwnerId == 0).Id;
        Assert.NotEmpty(session.Match.GetReachableTiles(infantry));
    }

    [Fact]
    public void PlayAutomated_LogsARejectedOrderOnce()
    {
        BattlefieldSession session = BattlefieldSession.Open(
            Path.Combine(AppContext.BaseDirectory, "Data"),
            new RejectCommander());
        session.CampaignAuto = true;

        session.PlayAutomated();
        int lines = session.Log.Lines.Count;
        session.PlayAutomated();

        Assert.Equal(lines, session.Log.Lines.Count);
        Assert.Contains(session.Log.Lines, line => line.Contains("rejected", StringComparison.Ordinal));
        Assert.False(session.ActiveSideIsAutomated);
    }

    private sealed class RejectCommander : ISideCommander
    {
        public AiOrder Choose(Match match, int ownerId) => new(AiOrderKind.AdvancePhase, 0);

        public bool TryStep(Match match, int ownerId) => false;

        public bool TryApply(Match match, int ownerId, AiOrder order) => false;
    }
}
