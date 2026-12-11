
namespace Strategy.Core.Rules;

/// <summary>Hex distance used by movement, attacks, and skills.</summary>
public static class MovementRules
{
    /// <summary>Hex steps between two coordinates.</summary>
    public static int Distance(HexCoord from, HexCoord to) => from.DistanceTo(to);

    /// <summary>
    /// True when <paramref name="to"/> is at most <paramref name="range"/> hexes from <paramref name="from"/>.
    /// A range of zero contains only the origin hex.
    /// </summary>
    public static bool IsWithinRange(HexCoord from, HexCoord to, int range)
    {
        if (range < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(range), range, "Range cannot be negative.");
        }

        return Distance(from, to) <= range;
    }

    /// <summary>
    /// True when the hex distance from <paramref name="from"/> to <paramref name="to"/>
    /// is from <paramref name="minimum"/> through <paramref name="maximum"/>.
    /// </summary>
    public static bool IsWithinRange(HexCoord from, HexCoord to, int minimum, int maximum)
    {
        if (minimum < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimum), minimum, "Range cannot be negative.");
        }

        if (maximum < minimum)
        {
            throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "Maximum range cannot be below the minimum.");
        }

        int distance = Distance(from, to);
        return distance >= minimum && distance <= maximum;
    }
}
