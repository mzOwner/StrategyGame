namespace Strategy.Core.Villages;

/// <summary>An item the market sells for food. The item definition stays in the content catalog.</summary>
public sealed class MarketItem
{
    /// <summary>Creates an offer. One purchase adds one item of this id to the armory.</summary>
    public MarketItem(string itemId, int price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        if (price < 1 || price > VillageLimits.MaxPrice)
        {
            throw new ArgumentOutOfRangeException(nameof(price), price, $"A market price must be from 1 through {VillageLimits.MaxPrice}.");
        }

        ItemId = itemId;
        Price = price;
    }

    /// <summary>Item content id.</summary>
    public string ItemId { get; }

    /// <summary>Food spent for one item.</summary>
    public int Price { get; }
}
