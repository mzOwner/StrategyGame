using Strategy.Core.Units;

namespace Strategy.Core.Villages;

/// <summary>
/// A unit type the village can recruit.
/// <see cref="Level"/> is the recruiting house level that opens this type.
/// <see cref="Rank"/> is the grade a new recruit of this type is created with. The unit's own level stays 1.
/// <see cref="Population"/> is the population at unit level 15 at that rank. Earlier levels stay near 1 or 2 and then climb.
/// Each rank above <see cref="Rank"/> adds 2 to that level-15 population.
/// The food price depends on the unit's level and its training quality, and that price is not defined yet.
/// </summary>
public sealed class RecruitOffer
{
    /// <summary>
    /// Creates an offer for <paramref name="unitTypeId"/>.
    /// <paramref name="population"/> is the population at unit level 15 at the unlock rank.
    /// <paramref name="unitClassId"/> is the arm that shares a building. When it is omitted, the unit type is its own class.
    /// <paramref name="level"/> is the house level required before this type can be recruited.
    /// <paramref name="rank"/> is the grade a new recruit starts at.
    /// </summary>
    public RecruitOffer(string unitTypeId, int population = 1, string? unitClassId = null, int level = 1, UnitRank rank = UnitRank.Recruit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        if (population < 1 || population > VillageLimits.MaxCap)
        {
            throw new ArgumentOutOfRangeException(nameof(population), population, $"Recruit population must be from 1 through {VillageLimits.MaxCap}.");
        }

        if (level < 1 || level > VillageLimits.MaxBuildingLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Recruit level must be from 1 through {VillageLimits.MaxBuildingLevel}.");
        }

        if (!Enum.IsDefined(rank))
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Recruit rank must be from Recruit through Legend.");
        }

        if (unitClassId is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(unitClassId);
        }

        UnitTypeId = unitTypeId;
        UnitClassId = string.IsNullOrWhiteSpace(unitClassId) ? unitTypeId : unitClassId;
        Population = population;
        Level = level;
        Rank = rank;
    }

    /// <summary>Unit type id, such as "light-infantry".</summary>
    public string UnitTypeId { get; }

    /// <summary>Class id shared with the building that recruits this type, such as "infantry".</summary>
    public string UnitClassId { get; }

    /// <summary>Population at unit level 15 at <see cref="Rank"/>. A Recruit unlock starts at 1. Every later unlock rank starts at 2.</summary>
    public int Population { get; }

    /// <summary>Recruiting house level required before this type can be recruited. Barracks, stable, archery, and the siege workshop each run from 1 through 15.</summary>
    public int Level { get; }

    /// <summary>Grade a new recruit of this type is created with. The unit's own level stays 1.</summary>
    public UnitRank Rank { get; }

    /// <summary>
    /// Population this unit takes at <paramref name="level"/> and <paramref name="rank"/>.
    /// Levels 1 and 2 stay at the start, then the cost climbs with the square of the way to level 15.
    /// A rank above <see cref="Rank"/> adds 2 at level 15, and the same fraction of that 2 before then.
    /// Levels above 15 stay at the level-15 population.
    /// </summary>
    public int PopulationAt(int level, UnitRank rank)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "Unit level must be at least 1.");
        }

        if (!Enum.IsDefined(rank))
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Unit rank must be from Recruit through Legend.");
        }

        int steps = Math.Min(level, 15) - 1;
        int aboveUnlock = Math.Max(0, (int)rank - (int)Rank);
        int developed = Population + aboveUnlock * 2;
        int start = Rank == UnitRank.Recruit ? 1 : 2;
        if (steps == 0)
        {
            return start;
        }

        double progress = steps / 14d;
        int grown = (int)Math.Round((developed - start) * progress * progress, MidpointRounding.AwayFromZero);
        return start + grown;
    }
}
