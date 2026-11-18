namespace Strategy.Core.Maps;

/// <summary>How a completed route interacts with a land-water boundary.</summary>
public enum BoundaryMove
{
    /// <summary>No coastline staging and no medium change.</summary>
    Normal,

    /// <summary>The move stops on a coastal hex of the same medium. It spends the movement action and the rest of the allowance.</summary>
    Approach,

    /// <summary>The move steps from a coastal hex onto the other medium. It spends the movement action and the whole allowance.</summary>
    Crossing
}

/// <summary>
/// Land-water staging for units without the naval passive.
/// A coastal land hex touches water. A coastal water hex touches land.
/// Crossing is only the single step off the coast, and a path cannot continue past that step.
/// </summary>
public static class LandWaterTransition
{
    /// <summary>True when the hex is water.</summary>
    public static bool IsWater(HexMap map, HexCoord hex)
    {
        return map.GetTile(hex).Terrain == TerrainType.Water;
    }

    /// <summary>True when the hex is enterable ground rather than water or a mountain.</summary>
    public static bool IsLand(HexMap map, HexCoord hex)
    {
        TerrainType terrain = map.GetTile(hex).Terrain;
        return terrain != TerrainType.Water && terrain != TerrainType.Mountain;
    }

    /// <summary>Land hex with at least one water neighbor.</summary>
    public static bool IsCoastalLand(HexMap map, HexCoord hex)
    {
        if (!map.Contains(hex) || !IsLand(map, hex))
        {
            return false;
        }

        foreach (HexCoord neighbor in map.Neighbors(hex))
        {
            if (IsWater(map, neighbor))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Water hex with at least one land neighbor.</summary>
    public static bool IsCoastalWater(HexMap map, HexCoord hex)
    {
        if (!map.Contains(hex) || !IsWater(map, hex))
        {
            return false;
        }

        foreach (HexCoord neighbor in map.Neighbors(hex))
        {
            if (IsLand(map, neighbor))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when a non-naval step would skip the coastline sequence.
    /// Naval callers should not use this. A step that stays on the origin medium is allowed.
    /// Leaving that medium is allowed only as the first step, from a coastal hex onto the other medium.
    /// </summary>
    public static bool RejectsStep(HexMap map, HexCoord origin, bool originOnWater, HexCoord from, HexCoord to)
    {
        ArgumentNullException.ThrowIfNull(map);
        bool fromWater = IsWater(map, from);
        bool toWater = IsWater(map, to);
        if (fromWater != originOnWater)
        {
            return true;
        }

        if (fromWater == toWater)
        {
            return false;
        }

        if (from != origin)
        {
            return true;
        }

        return originOnWater
            ? !IsCoastalWater(map, origin) || !IsCoastalLand(map, to)
            : !IsCoastalLand(map, origin) || !toWater;
    }

    /// <summary>True when every step of <paramref name="path"/> obeys <see cref="RejectsStep"/>.</summary>
    public static bool PathIsLegal(HexMap map, IReadOnlyList<HexCoord> path, bool hasNaval)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(path);
        if (hasNaval || path.Count < 2)
        {
            return true;
        }

        HexCoord origin = path[0];
        bool originOnWater = IsWater(map, origin);
        for (int index = 1; index < path.Count; index++)
        {
            if (RejectsStep(map, origin, originOnWater, path[index - 1], path[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Classifies a legal path. Naval paths and same-hex paths are <see cref="BoundaryMove.Normal"/>.</summary>
    public static BoundaryMove Classify(HexMap map, IReadOnlyList<HexCoord> path, bool hasNaval)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(path);
        if (hasNaval || path.Count < 2)
        {
            return BoundaryMove.Normal;
        }

        HexCoord origin = path[0];
        HexCoord destination = path[^1];
        bool originOnWater = IsWater(map, origin);
        bool destinationOnWater = IsWater(map, destination);
        if (originOnWater != destinationOnWater)
        {
            return BoundaryMove.Crossing;
        }

        if (!destinationOnWater && IsCoastalLand(map, destination))
        {
            return BoundaryMove.Approach;
        }

        if (destinationOnWater && IsCoastalWater(map, destination))
        {
            return BoundaryMove.Approach;
        }

        return BoundaryMove.Normal;
    }
}
