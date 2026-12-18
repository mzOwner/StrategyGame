using Strategy.Content.Catalog;
using Strategy.Content.Json;
using Strategy.Core.Items;

namespace Strategy.Content.Items;

internal static class ItemLoader
{
    public static Dictionary<string, Item> Load(string dataDirectory)
    {
        var items = new Dictionary<string, Item>(StringComparer.Ordinal);
        foreach ((string path, ItemRecord record) in JsonFiles.ReadAll<ItemRecord>(Path.Combine(dataDirectory, "Items")))
        {
            Item item = ToItem(record, path);
            ContentIndex.Add(items, item.Id, item, path);
        }

        return items;
    }

    private static Item ToItem(ItemRecord record, string path)
    {
        if (record.Slot is null)
        {
            throw new InvalidDataException($"Item slot is missing in '{path}'.");
        }

        try
        {
            return new Item(
                ContentIndex.RequireText(record.Id, "id", path),
                ContentIndex.RequireText(record.Name, "name", path),
                record.Slot.Value,
                record.AttackBonus,
                record.DefenseBonus,
                record.HealthBonus,
                record.AccuracyBonus,
                record.EvasionBonus,
                record.MovementBonus,
                record.CriticalBonus,
                record.MentalBonus);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"Invalid item in '{path}'.", exception);
        }
    }
}
