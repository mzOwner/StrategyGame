namespace Strategy.Core.Maps;

/// <summary>
/// Terrain stored on a hex. Movement cost and combat modifiers come from <see cref="TerrainDefinition"/>.
/// </summary>
public enum TerrainType
{
    /// <summary>High ground. It costs 999 movement, so a unit cannot enter it.</summary>
    Mountain,

    /// <summary>Open high ground. Occupying it grants an outgoing damage bonus.</summary>
    Hill,

    /// <summary>Trees. Occupying them grants an armor bonus against incoming physical damage.</summary>
    Forest,

    /// <summary>Open ground with no terrain modifier.</summary>
    Plain,

    /// <summary>Water. A land unit loses a percentage of its combat stats and no morale. Non-naval units are limited in how far they can operate.</summary>
    Water
}
