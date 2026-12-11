using Strategy.Core.Units;

namespace Strategy.Core.Tests.Units;

public class UnitRankTests
{
    [Fact]
    public void BonusPercent_RisesByTwoMorePointsEachStep()
    {
        Assert.Equal(0, UnitRanks.BonusPercent(UnitRank.Recruit));
        Assert.Equal(6, UnitRanks.BonusPercent(UnitRank.Regular));
        Assert.Equal(14, UnitRanks.BonusPercent(UnitRank.Veteran));
        Assert.Equal(24, UnitRanks.BonusPercent(UnitRank.Elite));
        Assert.Equal(36, UnitRanks.BonusPercent(UnitRank.Champion));
        Assert.Equal(50, UnitRanks.BonusPercent(UnitRank.Hero));
        Assert.Equal(66, UnitRanks.BonusPercent(UnitRank.Legend));
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitRanks.BonusPercent((UnitRank)0));
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitRanks.BonusPercent((UnitRank)8));
    }

    [Fact]
    public void Apply_RoundsTheGrownStatAndLeavesARecruitUnchanged()
    {
        Assert.Equal(130, UnitRanks.Apply(130, UnitRank.Recruit));
        Assert.Equal(148, UnitRanks.Apply(130, UnitRank.Veteran));
        Assert.Equal(216, UnitRanks.Apply(130, UnitRank.Legend));
        Assert.Equal(9656, UnitRanks.Apply(8470, UnitRank.Veteran));
        Assert.Equal(14060, UnitRanks.Apply(8470, UnitRank.Legend));
    }
}
