using Strategy.Client.Home;
using Strategy.Engine.Village;

namespace Strategy.Core.Tests.Client;

public class VillagePresenterTests
{
    [Fact]
    public void Screen_ShowsTheHeadquartersAndLeavesTheOtherPlotsOpen()
    {
        VillagePresenter presenter = Open();

        VillageScreen screen = presenter.Screen;

        Assert.Contains("FOOD 10000", screen.Hud, StringComparison.Ordinal);
        Assert.Contains("DIAMOND 150", screen.Hud, StringComparison.Ordinal);
        VillagePlotState headquarters = Plot(screen, "headquarters");
        Assert.True(headquarters.Standing);
        Assert.Equal(1, headquarters.Level);
        Assert.Equal(1, headquarters.Guards);
        Assert.False(Plot(screen, "farm").Standing);
        Assert.False(screen.ShowBar);
    }

    [Fact]
    public void Build_PaysTheFarmThroughThePicture()
    {
        VillagePresenter presenter = Open();
        presenter.Apply(new VillageInput(VillageInputKind.Select, "farm"));
        VillageAction build = Assert.Single(presenter.Screen.Actions, action => action.Label == "BUILD");

        presenter.Apply(new VillageInput(VillageInputKind.Action, build.Id));

        Assert.Equal("Farm is level 1.", presenter.Screen.BarDetail);
        Assert.True(Plot(presenter.Screen, "farm").Standing);
        Assert.Contains("FOOD 7400", presenter.Screen.Hud, StringComparison.Ordinal);
    }

    [Fact]
    public void Campaign_LeavesThePictureWithoutChangingTheVillage()
    {
        VillagePresenter presenter = Open();
        presenter.Apply(new VillageInput(VillageInputKind.Select, "gate"));

        presenter.Apply(new VillageInput(VillageInputKind.Action, "campaign"));

        Assert.True(presenter.CampaignRequested);
        Assert.Contains("FOOD 10000", presenter.Screen.Hud, StringComparison.Ordinal);
    }

    [Fact]
    public void Recruit_ShowsOnlyTheTypesTheHouseHasReached()
    {
        VillagePresenter presenter = Open();
        presenter.Apply(new VillageInput(VillageInputKind.Select, "barracks"));
        VillageAction build = Assert.Single(presenter.Screen.Actions, action => action.Label == "BUILD");
        presenter.Apply(new VillageInput(VillageInputKind.Action, build.Id));
        presenter.Apply(new VillageInput(VillageInputKind.Select, "barracks"));

        Assert.Contains(presenter.Screen.Actions, action => action.Id == "recruit:light-infantry");
        Assert.DoesNotContain(presenter.Screen.Actions, action => action.Id == "recruit:heavy-infantry");
        Assert.DoesNotContain(presenter.Screen.Actions, action => action.Id == "recruit:warrior");
    }

    private static VillagePresenter Open()
    {
        return new VillagePresenter(VillageHome.Open(Path.Combine(AppContext.BaseDirectory, "Data")));
    }

    private static VillagePlotState Plot(VillageScreen screen, string id)
    {
        return Assert.Single(screen.Plots, plot => plot.Id == id);
    }
}
