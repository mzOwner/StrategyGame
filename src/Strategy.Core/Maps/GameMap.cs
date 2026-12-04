using Strategy.Core.Rules;

namespace Strategy.Core.Maps;

/// <summary>
/// Pointy-top battlefield stored in axial coordinates.
/// Authored width and height are an odd-r rectangle: every column and row in that rectangle has one hex.
/// </summary>
public class HexMap
{
    private readonly Dictionary<HexCoord, HexTile> _tiles;
    private readonly List<HexTile> _order;

    /// <summary>
    /// Creates a map from a complete odd-r rectangle. The list does not need to be ordered,
    /// but it must contain each column and row once.
    /// </summary>
    public HexMap(string id, string name, int columns, int rows, IReadOnlyList<HexTile> tiles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (columns < 1 || columns > RuleLimits.MaxMapColumns)
        {
            throw new ArgumentOutOfRangeException(nameof(columns), columns, $"Width must be from 1 through {RuleLimits.MaxMapColumns}.");
        }

        if (rows < 1 || rows > RuleLimits.MaxMapRows)
        {
            throw new ArgumentOutOfRangeException(nameof(rows), rows, $"Height must be from 1 through {RuleLimits.MaxMapRows}.");
        }

        ArgumentNullException.ThrowIfNull(tiles);
        int area = checked(columns * rows);
        if (tiles.Count != area)
        {
            throw new ArgumentException("Tile count must equal width times height.", nameof(tiles));
        }

        Id = id;
        Name = name;
        Width = columns;
        Height = rows;
        _tiles = new Dictionary<HexCoord, HexTile>(tiles.Count);
        _order = new List<HexTile>(tiles.Count);

        foreach (HexTile tile in tiles)
        {
            ArgumentNullException.ThrowIfNull(tile);
            (int column, int row) = tile.Position.ToOddR();
            if (column < 0 || row < 0 || column >= columns || row >= rows)
            {
                throw new ArgumentException($"Tile {tile.Position} is outside the map.", nameof(tiles));
            }

            if (!_tiles.TryAdd(tile.Position, tile))
            {
                throw new ArgumentException($"Duplicate tile at {tile.Position}.", nameof(tiles));
            }
        }

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                HexCoord position = HexCoord.FromOddR(column, row);
                if (!_tiles.TryGetValue(position, out HexTile? tile))
                {
                    throw new ArgumentException($"The map is missing hex {column},{row}.", nameof(tiles));
                }

                _order.Add(tile);
            }
        }
    }

    /// <summary>Content id.</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Odd-r columns. This is the authored width, not a square-grid width.</summary>
    public int Width { get; }

    /// <summary>Odd-r rows. This is the authored height, not a square-grid height.</summary>
    public int Height { get; }

    /// <summary>Tiles in row-major odd-r order.</summary>
    public IReadOnlyList<HexTile> Tiles => _order;

    /// <summary>True when the hex was authored inside this rectangle.</summary>
    public bool Contains(HexCoord position) => _tiles.ContainsKey(position);

    /// <summary>Returns the tile at <paramref name="position"/>.</summary>
    public HexTile GetTile(HexCoord position)
    {
        if (!_tiles.TryGetValue(position, out HexTile? tile))
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "The position is outside the map.");
        }

        return tile;
    }

    /// <summary>Neighbors that lie inside the map, in <see cref="HexDirection"/> order.</summary>
    public IEnumerable<HexCoord> Neighbors(HexCoord position)
    {
        foreach (HexCoord neighbor in position.Neighbors())
        {
            if (Contains(neighbor))
            {
                yield return neighbor;
            }
        }
    }
}

/// <summary>Battlefield map. <see cref="HexMap"/> is the hex grid.</summary>
public sealed class GameMap : HexMap
{
    /// <summary>Creates a complete odd-r hex rectangle.</summary>
    public GameMap(string id, string name, int columns, int rows, IReadOnlyList<HexTile> tiles)
        : base(id, name, columns, rows, tiles)
    {
    }
}
