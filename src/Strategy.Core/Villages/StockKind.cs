namespace Strategy.Core.Villages;

/// <summary>
/// A stack the village keeps.
/// Food is the ordinary resource. A special stock is produced and held until a later rule spends it.
/// </summary>
public enum StockKind
{
    /// <summary>Produced by a structure and spent on ordinary village costs.</summary>
    Resource,

    /// <summary>Bought at the market. A structure may also produce one.</summary>
    Good,

    /// <summary>Produced and stored. Nothing spends it until a rule names the case. Diamond is this stock.</summary>
    Special
}
