namespace Strategy.Core.Villages;

/// <summary>
/// A unit type the village can recruit.
/// The food price depends on the unit's level and its training quality, and that price is not defined yet.
/// The population it takes also depends on the unit type and its level, and that amount is not defined yet.
/// Until then, a recruit takes one population.
/// </summary>
public sealed class RecruitOffer
{
    /// <summary>Creates an offer for <paramref name="unitTypeId"/>. <paramref name="population"/> is a stand-in until the real cost is defined.</summary>
    public RecruitOffer(string unitTypeId, int population = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        if (population < 1 || population > VillageLimits.MaxCap)
        {
            throw new ArgumentOutOfRangeException(nameof(population), population, $"Recruit population must be from 1 through {VillageLimits.MaxCap}.");
        }

        UnitTypeId = unitTypeId;
        Population = population;
    }

    /// <summary>Unit type id, such as "infantry".</summary>
    public string UnitTypeId { get; }

    /// <summary>Stand-in population taken when this unit is recruited. The real cost by type and level is not defined yet.</summary>
    public int Population { get; }
}
