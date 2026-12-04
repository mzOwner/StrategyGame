using Strategy.Core.Rules;

namespace Strategy.Core.Villages;

/// <summary>Amounts of stock held by one village. Missing stocks count as zero.</summary>
internal sealed class Stockpile
{
    private readonly Dictionary<string, int> _amounts = new(StringComparer.Ordinal);

    public int Get(string stockId)
    {
        return _amounts.TryGetValue(stockId, out int amount) ? amount : 0;
    }

    public void Set(string stockId, int amount)
    {
        if (amount <= 0)
        {
            _amounts.Remove(stockId);
            return;
        }

        _amounts[stockId] = amount;
    }

    public void Add(string stockId, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        _amounts[stockId] = RuleLimits.SaturatingAdd(Get(stockId), amount);
    }

    /// <summary>Pays every cost, or pays nothing when one stock is short.</summary>
    public bool TryPay(IReadOnlyList<GoodCost> costs)
    {
        foreach (GoodCost cost in costs)
        {
            if (Get(cost.GoodId) < cost.Amount)
            {
                return false;
            }
        }

        foreach (GoodCost cost in costs)
        {
            int left = Get(cost.GoodId) - cost.Amount;
            if (left <= 0)
            {
                _amounts.Remove(cost.GoodId);
            }
            else
            {
                _amounts[cost.GoodId] = left;
            }
        }

        return true;
    }
}
