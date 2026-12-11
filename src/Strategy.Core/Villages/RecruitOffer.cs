namespace Strategy.Core.Villages;

/// <summary>
/// A unit type the village can recruit.
/// The food price depends on the unit's level and its training quality, and that price is not defined yet.
/// The population it takes also depends on the unit type and its level, and that amount is not defined yet.
/// Until then, a recruit takes one population.
/// </summary>
public sealed class RecruitOffer
{
    /// <summary>
    /// Creates an offer for <paramref name="unitTypeId"/>.
    /// <paramref name="population"/> is a stand-in until the real cost is defined.
    /// <paramref name="unitClassId"/> is the arm that shares a building. When it is omitted, the unit type is its own class.
    /// </summary>
    public RecruitOffer(string unitTypeId, int population = 1, string? unitClassId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        if (population < 1 || population > VillageLimits.MaxCap)
        {
            throw new ArgumentOutOfRangeException(nameof(population), population, $"Recruit population must be from 1 through {VillageLimits.MaxCap}.");
        }

        if (unitClassId is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(unitClassId);
        }

        UnitTypeId = unitTypeId;
        UnitClassId = string.IsNullOrWhiteSpace(unitClassId) ? unitTypeId : unitClassId;
        Population = population;
    }

    /// <summary>Unit type id, such as "light-infantry".</summary>
    public string UnitTypeId { get; }

    /// <summary>Class id shared with the building that recruits this type, such as "infantry".</summary>
    public string UnitClassId { get; }

    /// <summary>Stand-in population taken when this unit is recruited. The real cost by type and level is not defined yet.</summary>
    public int Population { get; }
}
