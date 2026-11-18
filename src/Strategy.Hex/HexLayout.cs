namespace Strategy.Hex;

/// <summary>A point in the plane used by hex layout math. Y grows downward, matching the renderer.</summary>
public readonly record struct HexPoint(float X, float Y);

/// <summary>
/// Pointy-top hex layout. Size is the distance from a hex center to a vertex.
/// The formulas are the axial pointy-top conversion: flat edges are vertical.
/// </summary>
public static class HexLayout
{
    private const double Sqrt3 = 1.7320508075688772935;

    /// <summary>Center of <paramref name="hex"/> when hex (0, 0) is at the origin.</summary>
    public static HexPoint ToWorld(HexCoord hex, float size)
    {
        EnsureSize(size);
        double x = size * (Sqrt3 * hex.Q + Sqrt3 / 2d * hex.R);
        double y = size * (1.5d * hex.R);
        return new HexPoint((float)x, (float)y);
    }

    /// <summary>Hex that contains <paramref name="point"/>. Points on an edge round with the cube rule.</summary>
    public static HexCoord FromWorld(HexPoint point, float size)
    {
        EnsureSize(size);
        double q = (Sqrt3 / 3d * point.X - 1d / 3d * point.Y) / size;
        double r = (2d / 3d * point.Y) / size;
        return Round(q, r);
    }

    /// <summary>
    /// Offset from a hex center to vertex <paramref name="index"/>.
    /// Index 0 is the upper-right vertex and the vertices proceed clockwise, so index 2 is the bottom and index 5 is the top.
    /// </summary>
    public static HexPoint Corner(float size, int index)
    {
        EnsureSize(size);
        if (index is < 0 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "A hex has six corners.");
        }

        double angle = Math.PI / 180d * (60d * index - 30d);
        return new HexPoint((float)(size * Math.Cos(angle)), (float)(size * Math.Sin(angle)));
    }

    private static HexCoord Round(double q, double r)
    {
        double s = -q - r;
        int roundedQ = (int)Math.Round(q, MidpointRounding.AwayFromZero);
        int roundedR = (int)Math.Round(r, MidpointRounding.AwayFromZero);
        int roundedS = (int)Math.Round(s, MidpointRounding.AwayFromZero);
        double diffQ = Math.Abs(roundedQ - q);
        double diffR = Math.Abs(roundedR - r);
        double diffS = Math.Abs(roundedS - s);

        if (diffQ > diffR && diffQ > diffS)
        {
            roundedQ = -roundedR - roundedS;
        }
        else if (diffR > diffS)
        {
            roundedR = -roundedQ - roundedS;
        }

        return new HexCoord(roundedQ, roundedR);
    }

    private static void EnsureSize(float size)
    {
        if (size <= 0f || float.IsNaN(size) || float.IsInfinity(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "Hex size must be positive.");
        }
    }
}
