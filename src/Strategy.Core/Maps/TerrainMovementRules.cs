namespace Strategy.Core.Maps;

/// <summary>
/// Entry rules for a hex. Mountains are always blocked.
/// A non-naval unit may not operate more than the water rule's hex distance from the move's origin
/// while the destination is water or the move started on water. Naval units skip that cap.
/// </summary>
public static class TerrainMovementRules
{
    /// <summary>True when a unit is allowed to be placed on the tile.</summary>
    public static bool CanOccupy(HexTile tile, TerrainDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(tile);
        ArgumentNullException.ThrowIfNull(definition);
        return tile.Passable
            && definition.Passable
            && tile.Terrain != TerrainType.Mountain
            && definition.Terrain != TerrainType.Mountain;
    }

    /// <summary>
    /// True when pathfinding must not enter <paramref name="tile"/>.
    /// <paramref name="waterHexDistance"/> is the configured non-naval cap, or null when water has none.
    /// </summary>
    public static bool Rejects(
        TerrainDefinition destination,
        int? waterHexDistance,
        bool hasNaval,
        bool originOnWater,
        HexCoord origin,
        HexCoord tile)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (destination.Terrain == TerrainType.Mountain || !destination.Passable)
        {
            return true;
        }

        if (hasNaval || waterHexDistance is not int limit)
        {
            return false;
        }

        bool restricted = destination.Terrain == TerrainType.Water || originOnWater;
        return restricted && origin.DistanceTo(tile) > limit;
    }
}
