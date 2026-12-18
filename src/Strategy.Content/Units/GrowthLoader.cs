using Strategy.Content.Catalog;
using Strategy.Content.Json;
using Strategy.Core.Units;

namespace Strategy.Content.Units;

internal static class GrowthLoader
{
    public static UnitGrowthExponents Load(string dataDirectory)
    {
        string path = Path.Combine(dataDirectory, "UnitGrowth", "exponents.json");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Unit growth exponents were not found.", path);
        }

        GrowthExponentRecord record = JsonFiles.Read<GrowthExponentRecord>(path);
        try
        {
            var exponents = new UnitGrowthExponents(
                record.Health,
                record.Attack,
                record.Defense,
                record.Accuracy,
                record.Evasion,
                record.Critical);
            exponents.Validate();
            return exponents;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidDataException($"Invalid growth exponents in '{path}'.", exception);
        }
    }
}
