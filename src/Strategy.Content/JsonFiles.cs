using System.Text.Json;

namespace Strategy.Content;

internal static class JsonFiles
{
    internal static List<(string Path, T Value)> ReadAll<T>(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Required data folder was not found: {directory}");
        }

        var results = new List<(string Path, T Value)>();
        foreach (string path in Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.OrdinalIgnoreCase))
        {
            results.Add((path, Read<T>(path)));
        }

        return results;
    }

    internal static T Read<T>(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, JsonDefaults.Options)
                ?? throw new InvalidDataException($"JSON file was empty: '{path}'.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Invalid JSON in '{path}'.", exception);
        }
    }
}
