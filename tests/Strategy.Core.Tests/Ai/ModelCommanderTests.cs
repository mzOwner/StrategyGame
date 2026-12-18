using System.Net;
using System.Text;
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

public class ModelCommanderTests
{
    [Fact]
    public void TryRead_AcceptsAFencedOrder()
    {
        const string text = """
            ```json
            {"kind":"Move","actorId":2,"q":1,"r":0}
            ```
            """;

        Assert.True(ModelOrder.TryRead(text, out AiOrder order));
        Assert.Equal(AiOrderKind.Move, order.Kind);
        Assert.Equal(new EntityId(2), order.ActorId);
        Assert.Equal(new HexCoord(1, 0), order.Destination);
    }

    [Fact]
    public void Step_UsesTheModelOrder()
    {
        Match match = AdjacentBattle();
        var model = new ScriptModel("""{"kind":"Finish","actorId":2}""");

        Assert.True(new ModelCommander(model).TryStep(match, 1));

        Assert.Equal(1, model.Calls);
        Assert.True(match.IsNormalActivationComplete(new EntityId(2)));
        Assert.Equal(40, match.FindUnit(new EntityId(1))!.Stats.Health);
    }

    [Fact]
    public void Step_FallsBackWhenTheModelNamesAnotherOwnersUnit()
    {
        Match match = AdjacentBattle();
        int health = match.FindUnit(new EntityId(1))!.Stats.Health;
        var model = new ScriptModel("""{"kind":"Attack","actorId":1,"targetId":2}""");

        Assert.True(new ModelCommander(model).TryStep(match, 1));

        Unit? struck = match.FindUnit(new EntityId(1));
        Assert.True(struck is null || struck.Stats.Health < health);
    }

    [Fact]
    public void Step_FallsBackWhenTheModelIsSilent()
    {
        Match match = AdjacentBattle();
        int health = match.FindUnit(new EntityId(1))!.Stats.Health;

        Assert.True(new ModelCommander(new ScriptModel("")).TryStep(match, 1));

        Unit? struck = match.FindUnit(new EntityId(1));
        Assert.True(struck is null || struck.Stats.Health < health);
    }

    [Fact]
    public void Briefing_GivesTheModelTheStaffLine()
    {
        Match match = AdjacentBattle();
        var model = new ScriptModel("""{"kind":"Finish","actorId":2}""");

        Assert.True(new ModelCommander(model).TryStep(match, 1));

        Assert.Contains("expert", model.Instructions, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("staff", model.User, StringComparison.Ordinal);
        Assert.Contains("Attack", model.User, StringComparison.Ordinal);
    }

    [Fact]
    public void Complete_PostsTheKeyAndReadsTheOrder()
    {
        var handler = new StubHandler("""{"choices":[{"message":{"content":"{\"kind\":\"Finish\",\"actorId\":2}"}}]}""");
        using var model = new OpenAiChatModel(handler, new Uri("https://example.test/v1/chat/completions"), "test-key", "game-model");

        string text = model.Complete("system", "user");

        Assert.Contains("Finish", text, StringComparison.Ordinal);
        Assert.Equal("Bearer test-key", handler.Authorization);
        Assert.Contains("\"model\":\"game-model\"", handler.Body, StringComparison.Ordinal);
        Assert.Contains("\"max_tokens\":256", handler.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("test-key", handler.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void Complete_RejectsAnUnboundedResponse()
    {
        var handler = new StubHandler(new string('x', 70_000));
        using var model = new OpenAiChatModel(handler, new Uri("https://example.test/v1/chat/completions"), "test-key", "game-model");

        Assert.Throws<InvalidOperationException>(() => model.Complete("system", "user"));
    }

    [Theory]
    [InlineData("https://api.openai.com/v1", "https://api.openai.com/v1/chat/completions")]
    [InlineData("http://localhost:11434/v1", "http://localhost:11434/v1/chat/completions")]
    [InlineData("http://example.test/v1", "")]
    [InlineData("https://user:pass@api.openai.com/v1", "")]
    [InlineData("https://169.254.169.254/v1", "")]
    [InlineData("https://metadata.google.internal/v1", "")]
    public void TryEndpoint_AllowsHttpsAndLocalhost(string input, string expected)
    {
        bool created = OpenAiChatModel.TryEndpoint(input, out Uri endpoint);
        if (expected.Length == 0)
        {
            Assert.False(created);
            return;
        }

        Assert.True(created);
        Assert.Equal(expected, endpoint.ToString().TrimEnd('/'));
    }

    private static Match AdjacentBattle()
    {
        Match match = TestMatches.Start(TestMaps.Row(TerrainType.Plain, TerrainType.Plain), maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 4, ownerId: 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 20, attack: 8, ownerId: 1), HexCoord.FromOddR(1, 0)));
        TestMatches.Advance(match, 4);
        Assert.Equal(TurnPhase.Action, match.Phase);
        return match;
    }

    private sealed class ScriptModel : IBattleModel
    {
        private readonly string _text;

        public ScriptModel(string text)
        {
            _text = text;
        }

        public int Calls { get; private set; }

        public string Instructions { get; private set; } = "";

        public string User { get; private set; } = "";

        public string Complete(string system, string user)
        {
            Calls++;
            Instructions = system;
            User = user;
            return _text;
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly string _response;

        public StubHandler(string response)
        {
            _response = response;
        }

        public string? Authorization { get; private set; }

        public string Body { get; private set; } = "";

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null ? "" : request.Content.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_response, Encoding.UTF8, "application/json")
            };
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Send(request, cancellationToken));
        }
    }
}
