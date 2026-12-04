using Strategy.Core.Experience;

namespace Strategy.Core.Tests.Experience;

public class ExperienceFormulaTests
{
    [Fact]
    public void Pay_GrowsWithTheEnemyAndPaysAPeerTheSquareOfItsLevel()
    {
        Assert.Equal(100, ExperienceFormulas.Pay(enemy: 20, ours: 20));
        Assert.Equal(1350, ExperienceFormulas.Pay(enemy: 60, ours: 20));
        Assert.Equal(3375, ExperienceFormulas.Pay(enemy: 90, ours: 18));
        Assert.Equal(1600, ExperienceFormulas.Pay(enemy: 80, ours: 80));
        Assert.Equal(40, ExperienceFormulas.Pay(enemy: 20, ours: 80));
        Assert.Equal(315, ExperienceFormulas.Pay(enemy: 32, ours: 20));
    }

    [Fact]
    public void Pay_RoundsToTheNearestPointAndAnEmptyEnemyPaysNothing()
    {
        Assert.Equal(0, ExperienceFormulas.Pay(enemy: 0, ours: 10));
        Assert.Equal(0, ExperienceFormulas.Pay(enemy: 1, ours: 1));
        Assert.Equal(1, ExperienceFormulas.Pay(enemy: 2, ours: 2));
    }
}
