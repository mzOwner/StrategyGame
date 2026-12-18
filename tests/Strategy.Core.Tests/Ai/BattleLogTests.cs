using Strategy.Ai;
using Strategy.Ai.Command;
using Strategy.Ai.Debug;
using Strategy.Ai.Models;
using Strategy.Content;
using Strategy.Content.Catalog;
using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Ai;

public class BattleLogTests
{
    [Fact]
    public void Save_WritesTheNumberedTranscript()
    {
        var log = new DebugLog();
        log.Write("battle", "one");
        log.Write("order", "two");
        string path = Path.Combine(Path.GetTempPath(), "strategy-debug-log.txt");

        log.Save(path);

        Assert.Equal(log.Text, File.ReadAllText(path));
        Assert.Contains("1 battle one", log.Text, StringComparison.Ordinal);
        Assert.Contains("2 order two", log.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_RecordsTheOrderAndTheHit()
    {
        Match match = TestMatches.Start(TestMaps.Row(TerrainType.Plain, TerrainType.Plain), maxTurns: 4);
        Assert.True(match.TryPlaceUnit(TestUnits.Create(1, health: 40, attack: 4, ownerId: 0), HexCoord.FromOddR(0, 0)));
        Assert.True(match.TryPlaceUnit(TestUnits.Create(2, health: 20, attack: 8, ownerId: 1), HexCoord.FromOddR(1, 0)));
        var log = new DebugLog();

        BattleOutcome outcome = BattleSimulation.Run(match, new TacticalCommander(), new HashSet<int> { 0, 1 }, decisionLimit: 40, log);

        Assert.True(outcome.Completed);
        Assert.Contains("Attack", log.Text, StringComparison.Ordinal);
        Assert.Contains("defeated", log.Text, StringComparison.Ordinal);
        Assert.Contains("Match complete", log.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Run_RecordsACrossroadsBattle()
    {
        ContentCatalog catalog = ContentCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Data"));
        Match match = Crossroads(catalog);
        var log = new DebugLog();
        log.Write("battle", "Crossroads. Offline model, both sides. Content units and terrain modifiers. Tile entry cost is 1, and a hex beside an enemy adds no extra cost, so the armies can close. Mountains still cost 999.");
        BattleLog.WriteRoster(log, match);

        BattleOutcome outcome = BattleSimulation.Run(
            match,
            new ModelCommander(new OfflineBattleModel()),
            new HashSet<int> { 0, 1 },
            decisionLimit: 300,
            log);

        string path = Path.Combine(AppContext.BaseDirectory, "complex-battle.log");
        log.Save(path);
        Assert.True(outcome.Decisions > 10);
        Assert.Contains("jobs", log.Text, StringComparison.Ordinal);
        Assert.Contains("order", log.Text, StringComparison.Ordinal);
        Assert.Contains("result", log.Text, StringComparison.Ordinal);
        Assert.True(log.Lines.Count > 20);
    }

    private static Match Crossroads(ContentCatalog catalog)
    {
        const int width = 10;
        const int height = 6;
        var tiles = new List<MapTile>(width * height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                TerrainType terrain = TerrainType.Plain;
                int cost = 1;
                if ((x, y) is (4, 2) or (5, 2) or (4, 3))
                {
                    terrain = TerrainType.Forest;
                }
                else if ((x, y) is (6, 2))
                {
                    terrain = TerrainType.Hill;
                }
                else if ((x, y) is (5, 0) or (5, 1))
                {
                    terrain = TerrainType.Mountain;
                    cost = 999;
                }

                tiles.Add(new MapTile(HexCoord.FromOddR(x, y), terrain, cost));
            }
        }

        var rules = new GameRules
        {
            MaxPlayers = 2,
            MaxTurns = 8,
            MinimumDamage = catalog.Rules.MinimumDamage,
            EnemyAdjacentMovementCost = 0,
            HealthRecoveryPercent = catalog.Rules.HealthRecoveryPercent
        };
        var match = new Match(rules, new GameMap("crossroads", "Crossroads", width, height, tiles), catalog.Terrain);
        int next = 1;
        Place(catalog, match, ref next, "light-infantry", owner: 0, x: 1, y: 4, lead: true);
        Place(catalog, match, ref next, "light-infantry", owner: 0, x: 0, y: 3, lead: false);
        Place(catalog, match, ref next, "light-cavalry", owner: 0, x: 1, y: 2, lead: false);
        Place(catalog, match, ref next, "light-cavalry", owner: 1, x: 8, y: 2, lead: true);
        Place(catalog, match, ref next, "light-infantry", owner: 1, x: 8, y: 3, lead: false);
        Place(catalog, match, ref next, "light-infantry", owner: 1, x: 7, y: 3, lead: false);
        PlaceBuilding(match, ref next, BuildingKind.Base, owner: 0, x: 0, y: 5);
        PlaceBuilding(match, ref next, BuildingKind.Tower, owner: 0, x: 2, y: 4);
        PlaceBuilding(match, ref next, BuildingKind.Supply, owner: 0, x: 1, y: 1);
        PlaceBuilding(match, ref next, BuildingKind.Base, owner: 1, x: 9, y: 0);
        PlaceBuilding(match, ref next, BuildingKind.Supply, owner: 1, x: 8, y: 5);
        PlaceBuilding(match, ref next, BuildingKind.Tower, owner: 1, x: 7, y: 1);
        return match;
    }

    private static void Place(ContentCatalog catalog, Match match, ref int next, string type, int owner, int x, int y, bool lead)
    {
        Unit unit = catalog.CreateUnit(type, new EntityId(next++), owner);
        if (lead)
        {
            var general = new General(new EntityId(next++), owner == 0 ? "West" : "East", owner, mental: 40, level: 1);
            general.Learn(catalog.GetSkill("strike"));
            unit.Appoint(general);
        }

        Assert.True(match.TryPlaceUnit(unit, HexCoord.FromOddR(x, y), catalog.GetUnitEffects(type)));
    }

    private static void PlaceBuilding(Match match, ref int next, BuildingKind kind, int owner, int x, int y)
    {
        Assert.True(match.TryPlaceBuilding(new Building(new EntityId(next++), kind, owner), HexCoord.FromOddR(x, y)));
    }
}
