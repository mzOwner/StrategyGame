namespace Strategy.Core.Maps;

/// <summary>
/// Signed combat deltas for the hex a unit currently occupies.
/// Positive values raise an attribute. Penalties are negative. Zero changes nothing.
/// <see cref="StatPenaltyPercent"/> is not a flat delta. It removes that percent of each affected base stat.
/// </summary>
public readonly record struct TerrainModifier(
    int OutgoingDamage,
    int Armor,
    int Damage,
    int Defense,
    int Evasion,
    int Accuracy,
    int Critical,
    int Morale,
    int StatPenaltyPercent = 0)
{
    /// <summary>No terrain adjustment.</summary>
    public static TerrainModifier None => default;
}
