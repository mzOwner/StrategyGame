namespace Strategy.Hex;

/// <summary>Six neighbors of a pointy-top hex, starting at east and proceeding counter-clockwise.</summary>
public enum HexDirection
{
    /// <summary>Axial offset (+1, 0).</summary>
    East = 0,

    /// <summary>Axial offset (+1, -1).</summary>
    Northeast = 1,

    /// <summary>Axial offset (0, -1).</summary>
    Northwest = 2,

    /// <summary>Axial offset (-1, 0).</summary>
    West = 3,

    /// <summary>Axial offset (-1, +1).</summary>
    Southwest = 4,

    /// <summary>Axial offset (0, +1).</summary>
    Southeast = 5
}

/// <summary>
/// Axial hex coordinate. Q grows east and R grows southeast.
/// Cube coordinate S is always -Q-R, so the three axes stay balanced.
/// </summary>
public readonly record struct HexCoord(int Q, int R)
{
    private static readonly HexCoord[] Offsets =
    [
        new(1, 0),
        new(1, -1),
        new(0, -1),
        new(-1, 0),
        new(-1, 1),
        new(0, 1)
    ];

    /// <summary>Cube axis derived from <see cref="Q"/> and <see cref="R"/>.</summary>
    public int S => -Q - R;

    /// <summary>The hex one step in <paramref name="direction"/>.</summary>
    public HexCoord Neighbor(HexDirection direction)
    {
        if (!Enum.IsDefined(direction))
        {
            throw new ArgumentOutOfRangeException(nameof(direction), direction, "Hex direction is not defined.");
        }

        HexCoord offset = Offsets[(int)direction];
        return new HexCoord(Q + offset.Q, R + offset.R);
    }

    /// <summary>All six neighbors, in <see cref="HexDirection"/> order.</summary>
    public IEnumerable<HexCoord> Neighbors()
    {
        foreach (HexDirection direction in Enum.GetValues<HexDirection>())
        {
            yield return Neighbor(direction);
        }
    }

    /// <summary>Hex steps between two coordinates. This is cube distance, not square diagonal distance.</summary>
    public int DistanceTo(HexCoord other)
    {
        long dq = Math.Abs((long)Q - other.Q);
        long dr = Math.Abs((long)R - other.R);
        long s = -(long)Q - R;
        long otherS = -(long)other.Q - other.R;
        long ds = Math.Abs(s - otherS);
        long distance = (dq + dr + ds) / 2;
        return distance >= int.MaxValue ? int.MaxValue : (int)distance;
    }

    /// <summary>
    /// Converts an odd-r offset cell to axial coordinates.
    /// Authored rectangular maps store column and row this way; rules use the axial result.
    /// </summary>
    public static HexCoord FromOddR(int column, int row)
    {
        if (column < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(column), column, "Column cannot be negative.");
        }

        if (row < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(row), row, "Row cannot be negative.");
        }

        int q = column - (row - (row & 1)) / 2;
        return new HexCoord(q, row);
    }

    /// <summary>Converts this axial coordinate back to an odd-r column and row.</summary>
    public (int Column, int Row) ToOddR()
    {
        int column = Q + (R - (R & 1)) / 2;
        return (column, R);
    }

    /// <inheritdoc />
    public override string ToString() => $"{Q},{R}";
}
