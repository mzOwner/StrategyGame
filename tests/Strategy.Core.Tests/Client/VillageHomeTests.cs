using Strategy.Client.Home;
using Strategy.Core.Units;
using Strategy.Core.Villages;

namespace Strategy.Core.Tests.Client;

public class VillageHomeTests
{
    [Fact]
    public void Open_StartsThePlayerInTheirVillage()
    {
        VillageHome home = VillageHome.Open(Path.Combine(AppContext.BaseDirectory, "Data"));

        Assert.Null(home.LoadError);
        Assert.NotNull(home.Village);
        Assert.Equal("Home", home.Village.Name);
        Assert.Equal(1, home.Village.Level);
        Assert.Equal(10000, home.Village.GetStock("food"));
        Assert.Equal(150, home.Village.GetStock("diamond"));
        Assert.Contains(home.Village.Structures, structure => structure.Id == "headquarters" && structure.Level == 1);
    }

    [Fact]
    public void Raise_BuildsTheFarmAndRefusesTheNextStep()
    {
        VillageHome home = VillageHome.Open(Path.Combine(AppContext.BaseDirectory, "Data"));

        Assert.Equal("Farm is level 1.", home.Raise("farm"));
        Assert.Equal(
            "Raise the headquarters before that building can go higher.",
            home.Raise("farm"));
        Assert.Equal(7400, home.Village!.GetStock("food"));
    }

    [Fact]
    public void Recruit_NeedsTheBarracks()
    {
        VillageHome home = VillageHome.Open(Path.Combine(AppContext.BaseDirectory, "Data"));

        Assert.Equal("The building for that is not standing yet.", home.Recruit("light-infantry"));
        Assert.Empty(home.Village!.UnitsAtHome);
    }

    [Fact]
    public void Recruit_StartsAtTheHousesRankAndHoldsLaterTypes()
    {
        VillageHome home = VillageHome.Open(Path.Combine(AppContext.BaseDirectory, "Data"));

        Assert.Equal("Barracks is level 1.", home.Raise("barracks"));
        Assert.Equal("Light Infantry joined the roster.", home.Recruit("light-infantry"));
        Unit joined = Assert.Single(home.Village!.UnitsAtHome);
        Assert.Equal(1, joined.Level);
        Assert.Equal(UnitRank.Recruit, joined.Rank);
        Assert.Equal("That building is not high enough for that unit.", home.Recruit("heavy-infantry"));
        Assert.Equal("That building is not high enough for that unit.", home.Recruit("warrior"));
        Assert.Single(home.Village.UnitsAtHome);
    }

    [Fact]
    public void Describe_NamesAnAcceptedCommand()
    {
        Assert.Equal("Done.", VillageHome.Describe(VillageResult.Ok));
    }
}
