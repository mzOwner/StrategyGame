namespace Strategy.Content.Catalog;

internal static class ContentIndex
{
    internal static void Add<T>(Dictionary<string, T> destination, string id, T value, string path)
    {
        if (!destination.TryAdd(id, value))
        {
            throw new InvalidDataException($"Duplicate id '{id}' in '{path}'.");
        }
    }

    internal static string RequireText(string value, string field, string path)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidDataException($"Missing {field} in '{path}'.");
        }

        return value;
    }
}
