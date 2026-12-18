using Strategy.Content.Catalog;
using Strategy.Content.Json;
using Strategy.Content.Units;
using Strategy.Core.Buildings;
using Strategy.Core.Maps;
using Strategy.Core.Rules;

namespace Strategy.Content.Maps;

internal static class MapLoader
{
    public static Dictionary<string, MapTypeData> Load(
        string dataDirectory,
        IReadOnlyDictionary<string, UnitTypeData> units)
    {
        var maps = new Dictionary<string, MapTypeData>(StringComparer.Ordinal);
        foreach ((string path, MapRecord record) in JsonFiles.ReadAll<MapRecord>(Path.Combine(dataDirectory, "Maps")))
        {
            MapTypeData map = ToMap(record, path, units);
            ContentIndex.Add(maps, map.Id, map, path);
        }

        return maps;
    }

    private static MapTypeData ToMap(MapRecord record, string path, IReadOnlyDictionary<string, UnitTypeData> units)
    {
        if (record.Width < 1 || record.Height < 1
            || record.Width > RuleLimits.MaxMapColumns
            || record.Height > RuleLimits.MaxMapRows)
        {
            throw new InvalidDataException($"Map size is invalid in '{path}'.");
        }

        if (record.DefaultTerrain is null || record.DefaultMovementCost is null)
        {
            throw new InvalidDataException($"Map default terrain is incomplete in '{path}'.");
        }

        if (record.DefaultMovementCost.Value < 0 || record.DefaultMovementCost.Value > RuleLimits.MaxMovementCost)
        {
            throw new InvalidDataException($"Default movement cost must be from 0 through {RuleLimits.MaxMovementCost} in '{path}'.");
        }

        var overrides = new Dictionary<HexCoord, MapTile>();
        foreach (TileRecord tile in record.Tiles)
        {
            if (tile.Terrain is null || tile.MovementCost is null)
            {
                throw new InvalidDataException($"Tile override is incomplete in '{path}'.");
            }

            if (tile.X < 0 || tile.Y < 0 || tile.X >= record.Width || tile.Y >= record.Height)
            {
                throw new InvalidDataException($"Tile {tile.X},{tile.Y} is outside the map in '{path}'.");
            }

            HexCoord position = HexCoord.FromOddR(tile.X, tile.Y);

            MapTile mapTile;
            try
            {
                mapTile = new MapTile(position, tile.Terrain.Value, tile.MovementCost.Value);
            }
            catch (ArgumentOutOfRangeException exception)
            {
                throw new InvalidDataException($"Invalid tile {position} in '{path}'.", exception);
            }

            if (!overrides.TryAdd(position, mapTile))
            {
                throw new InvalidDataException($"Duplicate tile {position} in '{path}'.");
            }
        }

        var deployments = new List<UnitDeployment>(record.Deployments.Count);
        var occupied = new HashSet<HexCoord>();
        foreach (DeploymentRecord deployment in record.Deployments)
        {
            string unitTypeId = ContentIndex.RequireText(deployment.Unit, "deployment unit", path);
            if (!units.ContainsKey(unitTypeId))
            {
                throw new InvalidDataException($"Deployment unit '{unitTypeId}' was not found in '{path}'.");
            }

            if (deployment.Owner < 0)
            {
                throw new InvalidDataException($"Deployment owner cannot be negative in '{path}'.");
            }

            if (deployment.X < 0 || deployment.Y < 0 || deployment.X >= record.Width || deployment.Y >= record.Height)
            {
                throw new InvalidDataException($"Deployment {deployment.X},{deployment.Y} is outside the map in '{path}'.");
            }

            HexCoord position = HexCoord.FromOddR(deployment.X, deployment.Y);
            if (!occupied.Add(position))
            {
                throw new InvalidDataException($"Duplicate deployment at {deployment.X},{deployment.Y} in '{path}'.");
            }

            deployments.Add(new UnitDeployment(unitTypeId, deployment.Owner, position));
        }

        var buildings = new List<BuildingPlacement>(record.Buildings.Count);
        var bases = new HashSet<int>();
        foreach (BuildingRecord building in record.Buildings)
        {
            if (building.Kind is null)
            {
                throw new InvalidDataException($"Building kind is missing in '{path}'.");
            }

            if (building.Owner < 0)
            {
                throw new InvalidDataException($"Building owner cannot be negative in '{path}'.");
            }

            if (building.X < 0 || building.Y < 0 || building.X >= record.Width || building.Y >= record.Height)
            {
                throw new InvalidDataException($"Building {building.X},{building.Y} is outside the map in '{path}'.");
            }

            HexCoord position = HexCoord.FromOddR(building.X, building.Y);
            if (!occupied.Add(position))
            {
                throw new InvalidDataException($"Building {building.X},{building.Y} shares a hex in '{path}'.");
            }

            if (building.Kind == BuildingKind.Base && !bases.Add(building.Owner))
            {
                throw new InvalidDataException($"Owner {building.Owner} has more than one base in '{path}'.");
            }

            buildings.Add(new BuildingPlacement(building.Kind.Value, building.Owner, position));
        }

        foreach (UnitDeployment deployment in deployments)
        {
            if (!bases.Contains(deployment.OwnerId))
            {
                throw new InvalidDataException($"Owner {deployment.OwnerId} has units and no base in '{path}'.");
            }
        }

        return new MapTypeData
        {
            Id = ContentIndex.RequireText(record.Id, "id", path),
            Name = ContentIndex.RequireText(record.Name, "name", path),
            Width = record.Width,
            Height = record.Height,
            DefaultTerrain = record.DefaultTerrain.Value,
            DefaultMovementCost = record.DefaultMovementCost.Value,
            Overrides = overrides,
            Deployments = deployments,
            Buildings = buildings
        };
    }
}

internal sealed class MapTypeData
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }

    public TerrainType DefaultTerrain { get; init; }

    public int DefaultMovementCost { get; init; }

    public required Dictionary<HexCoord, MapTile> Overrides { get; init; }

    public required IReadOnlyList<UnitDeployment> Deployments { get; init; }

    public required IReadOnlyList<BuildingPlacement> Buildings { get; init; }
}
