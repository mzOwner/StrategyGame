using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Rules;

public class RuleLimitTests
{
    [Fact]
    public void Validate_RejectsAMatchThatCannotFit()
    {
        Assert.Throws<InvalidDataException>(() => new GameRules { MaxPlayers = RuleLimits.MaxPlayers + 1 }.Validate());
        Assert.Throws<InvalidDataException>(() => new GameRules { MaxTurns = GameRules.TurnCap + 1 }.Validate());
        Assert.Throws<InvalidDataException>(() => new GameRules { MinimumDamage = RuleLimits.MaxStat + 1 }.Validate());
    }

    [Fact]
    public void Map_RejectsASideLongerThanTheCap()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameMap("wide", "Wide", RuleLimits.MaxMapColumns + 1, 1, [new MapTile(HexCoord.FromOddR(0, 0), TerrainType.Plain, 1)]));
    }

    [Fact]
    public void UnitStats_RejectAStatAboveTheCap()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnitStats(40, attack: 1, defense: 0, movement: RuleLimits.MaxStat + 1, range: 1));
    }

    [Fact]
    public void Distance_StaysPositiveWhenTheCoordinatesAreFarApart()
    {
        int distance = new HexCoord(int.MaxValue, 0).DistanceTo(new HexCoord(int.MinValue, 0));

        Assert.True(distance > 0);
    }
}
