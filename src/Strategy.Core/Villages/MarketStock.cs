namespace Strategy.Core.Villages;

/// <summary>A resource or good the market sells for food.</summary>
public sealed class MarketStock
{
    /// <summary>Creates an offer. The price is food. The amount is how many of the stock one purchase adds.</summary>
    public MarketStock(string stockId, int price, int amount = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stockId);
        if (price < 1 || price > VillageLimits.MaxPrice)
        {
            throw new ArgumentOutOfRangeException(nameof(price), price, $"A market price must be from 1 through {VillageLimits.MaxPrice}.");
        }

        if (amount < 1 || amount > VillageLimits.MaxPile)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, $"A market amount must be from 1 through {VillageLimits.MaxPile}.");
        }

        StockId = stockId;
        Price = price;
        Amount = amount;
    }

    /// <summary>Stock added to the village.</summary>
    public string StockId { get; }

    /// <summary>Food spent for one purchase.</summary>
    public int Price { get; }

    /// <summary>How many of <see cref="StockId"/> one purchase adds.</summary>
    public int Amount { get; }
}
