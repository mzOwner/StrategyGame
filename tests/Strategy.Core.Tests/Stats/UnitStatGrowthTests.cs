using Strategy.Core.Units;

namespace Strategy.Core.Tests.Stats;

public class UnitStatGrowthTests
{
    [Fact]
    public void Develop_LevelOneReturnsTheBase()
    {
        Assert.Equal(100, UnitStatGrowth.Develop(100, 0.194m, 2.40m, 1));
    }

    [Fact]
    public void Develop_RoundsOnlyTheFinalValue()
    {
        Assert.Equal(119, UnitStatGrowth.Develop(100, 0.194m, 2.40m, 2));
        Assert.Equal(202, UnitStatGrowth.Develop(100, 0.194m, 2.40m, 3));
        Assert.Equal(56, UnitStatGrowth.Develop(50, 0.117m, 2.20m, 2));
    }

    [Fact]
    public void Develop_RejectsALevelOutsideOneThroughFifteen()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitStatGrowth.Develop(100, 0.194m, 2.40m, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitStatGrowth.Develop(100, 0.194m, 2.40m, 16));
    }
}
