namespace Strategy.Core.Villages;

/// <summary>An amount of one stock spent or granted by a village rule.</summary>
public sealed class GoodCost
{
    /// <summary>Creates a cost. The amount is at least one and at most <see cref="VillageLimits.MaxPile"/>.</summary>
    public GoodCost(string goodId, int amount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(goodId);
        if (amount < 1 || amount > VillageLimits.MaxPile)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, $"A stock amount must be from 1 through {VillageLimits.MaxPile}.");
        }

        GoodId = goodId;
        Amount = amount;
    }

    /// <summary>Stock id, such as "food" or "diamond".</summary>
    public string GoodId { get; }

    /// <summary>How many of <see cref="GoodId"/> this cost moves.</summary>
    public int Amount { get; }
}
