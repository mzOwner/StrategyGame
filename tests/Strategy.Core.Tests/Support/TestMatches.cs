using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;

namespace Strategy.Core.Tests.Support;

/// <summary>Match construction and the turn clock shared by the rule tests.</summary>
public static class TestMatches
{
    /// <summary>A two-player battle on <paramref name="map"/>. The clock starts at turn 1, player 0, start phase.</summary>
    public static Match Start(
        GameMap map,
        int players = 2,
        int maxTurns = 4,
        TerrainLibrary? terrain = null,
        int enemyAdjacentMovementCost = 0,
        BattleSides? sides = null)
    {
        var rules = new GameRules
        {
            MaxPlayers = players,
            MaxTurns = maxTurns,
            EnemyAdjacentMovementCost = enemyAdjacentMovementCost
        };
        return new Match(rules, map, terrain, sides);
    }

    /// <summary>Advances <paramref name="phases"/> and fails the test if the clock rejects one.</summary>
    public static void Advance(Match match, int phases)
    {
        for (int step = 0; step < phases; step++)
        {
            Assert.True(match.TryAdvancePhase());
        }
    }
}
