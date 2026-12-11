using Strategy.Core.Entities;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Support;

/// <summary>Units and generals with explicit stats. Unspecified stats use the small test defaults.</summary>
public static class TestUnits
{
    /// <summary>A unit named Test. Mental stays zero.</summary>
    public static Unit Create(
        int id,
        int health = 40,
        int attack = 5,
        int defense = 1,
        int movement = 3,
        int range = 1,
        int minimumRange = 0,
        int ownerId = 0,
        int accuracy = 0,
        int evasion = 0,
        int critical = 0,
        int level = 1)
    {
        return new Unit(
            new EntityId(id),
            "test",
            "Test",
            new UnitStats(health, attack, defense, movement, range, accuracy, evasion, critical, minimumRange: minimumRange),
            ownerId,
            level);
    }
}
