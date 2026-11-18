using Strategy.Core.Entities;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Stats;

public class UnitStatTests
{
    [Fact]
    public void UnitStats_KeepLargeAccuracyEvasionCriticalAndMovement()
    {
        var stats = new UnitStats(
            maxHealth: 100,
            attack: 24,
            defense: 8,
            movement: 325,
            range: 1,
            accuracy: 150,
            evasion: 100,
            critical: 325,
            mental: 0);

        var unit = new Unit(new EntityId(1), "infantry", "Infantry", stats, ownerId: 0);

        Assert.Equal(325, unit.Stats.Movement);
        Assert.Equal(150, unit.Stats.Accuracy);
        Assert.Equal(100, unit.Stats.Evasion);
        Assert.Equal(325, unit.Stats.Critical);
        Assert.Equal(0, unit.Stats.Mental);
    }

    [Fact]
    public void Unit_RejectsMentalAboveZero()
    {
        var stats = new UnitStats(40, attack: 1, defense: 0, movement: 20, range: 1, mental: 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => new Unit(new EntityId(1), "test", "Test", stats, ownerId: 0));
    }

    [Fact]
    public void General_HoldsMentalAboveZero()
    {
        var general = new General(new EntityId(1), "Commander", ownerId: 0, mental: 150);

        Assert.Equal(150, general.Mental);
        Assert.Throws<ArgumentOutOfRangeException>(() => new General(new EntityId(2), "Commander", ownerId: 0, mental: 0));
    }
}
