namespace Strategy.Core.Villages;

/// <summary>One resource or good the village can store.</summary>
public sealed class StockDefinition
{
    /// <summary>Creates a stock. The id is the key used by costs, yields, and the market.</summary>
    public StockDefinition(string id, string name, StockKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Stock kind is not defined.");
        }

        Id = id;
        Name = name;
        Kind = kind;
    }

    /// <summary>Content id.</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Whether this stack is a resource or a good.</summary>
    public StockKind Kind { get; }
}
