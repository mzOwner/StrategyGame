using Strategy.Core.Maps;

namespace Strategy.Core.Tests.Support;

/// <summary>Small authored maps shared by the rule tests.</summary>
public static class TestMaps
{
    /// <summary>A rectangle of odd-r hexes. Open tiles are plain and cost one movement unless a callback says otherwise.</summary>
    public static GameMap Rectangle(
        int columns,
        int rows,
        Func<int, int, TerrainType>? terrain = null,
        Func<int, int, int>? cost = null,
        Func<int, int, bool>? passable = null,
        string id = "field",
        string name = "Field")
    {
        var tiles = new List<MapTile>(columns * rows);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                bool open = passable?.Invoke(column, row) ?? true;
                TerrainType kind = terrain?.Invoke(column, row) ?? (open ? TerrainType.Plain : TerrainType.Water);
                tiles.Add(new MapTile(
                    HexCoord.FromOddR(column, row),
                    kind,
                    cost?.Invoke(column, row) ?? 1,
                    open));
            }
        }

        return new GameMap(id, name, columns, rows, tiles);
    }

    /// <summary>One row of tiles, each costing one movement.</summary>
    public static GameMap Row(params TerrainType[] terrain)
    {
        var tiles = new List<MapTile>(terrain.Length);
        for (int column = 0; column < terrain.Length; column++)
        {
            tiles.Add(new MapTile(HexCoord.FromOddR(column, 0), terrain[column], movementCost: 1, passable: true));
        }

        return new GameMap("row", "Row", terrain.Length, 1, tiles);
    }
}
