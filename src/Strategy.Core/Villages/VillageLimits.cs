namespace Strategy.Core.Villages;

/// <summary>Upper bounds for authored village rules.</summary>
public static class VillageLimits
{
    /// <summary>Highest level a village building can reach. Fifteen shared levels spend the user's 150 construction points.</summary>
    public const int MaxBuildingLevel = 15;

    /// <summary>Highest user level. One construction point is granted at each level.</summary>
    public const int MaxUserLevel = 150;

    /// <summary>Highest general level. Three times the highest command hall level.</summary>
    public const int MaxGeneralLevel = MaxBuildingLevel * 3;

    /// <summary>Roster size or general count one village ruleset may allow.</summary>
    public const int MaxCap = 999;

    /// <summary>Population one headquarters level may hold.</summary>
    public const int MaxPopulation = 9999;

    /// <summary>Food price of one market offer.</summary>
    public const int MaxPrice = 99999;

    /// <summary>Output of one structure for one day.</summary>
    public const int MaxYield = 99999;

    /// <summary>Defense one gate level may add.</summary>
    public const int MaxDefense = 9999;

    /// <summary>Amount of one stock named in the rules, or granted by one purchase.</summary>
    public const int MaxPile = 999_999_999;
}
