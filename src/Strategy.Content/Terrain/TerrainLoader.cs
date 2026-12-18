using Strategy.Content.Catalog;
using Strategy.Content.Json;
using Strategy.Core.Maps;

namespace Strategy.Content.Terrain;

internal static class TerrainLoader
{
    public static TerrainLibrary Load(string dataDirectory)
    {
        return LoadTerrain(dataDirectory);
    }

    private static TerrainLibrary LoadTerrain(string dataDirectory)
    {
        string path = Path.Combine(dataDirectory, "Terrain", "terrain.json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Terrain definitions were not found.", path);
        }

        TerrainFile file = JsonFiles.Read<TerrainFile>(path);
        if (file.Terrains.Count == 0)
        {
            throw new InvalidDataException($"Terrain file '{path}' does not define any terrain.");
        }

        var library = new TerrainLibrary();
        var seen = new HashSet<TerrainType>();
        foreach (TerrainRecord record in file.Terrains)
        {
            if (record.Terrain is null || record.MovementCost is null || record.Passable is null)
            {
                throw new InvalidDataException($"Terrain definition is incomplete in '{path}'.");
            }

            if (!seen.Add(record.Terrain.Value))
            {
                throw new InvalidDataException($"Duplicate terrain '{record.Terrain}' in '{path}'.");
            }

            try
            {
                library.Set(new TerrainDefinition(
                    record.Terrain.Value,
                    record.MovementCost.Value,
                    record.Passable.Value,
                    record.OutgoingDamage ?? 0,
                    record.Armor ?? 0,
                    record.StatPenaltyPercent ?? 0,
                    record.NavalMorale ?? 0,
                    record.MaxHexDistance,
                    record.NavalPassiveId));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidDataException($"Invalid terrain '{record.Terrain}' in '{path}'.", exception);
            }
        }

        foreach (TerrainType terrain in Enum.GetValues<TerrainType>())
        {
            if (!seen.Contains(terrain))
            {
                throw new InvalidDataException($"Terrain '{terrain}' is missing from '{path}'.");
            }
        }

        return library;
    }
}
