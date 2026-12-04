using Strategy.Core.Rules;
using Strategy.Core.Units;

namespace Strategy.Core.Villages;

/// <summary>A general the village can recruit, and the general it may start with.</summary>
public sealed class GeneralOffer
{
    /// <summary>
    /// Creates an offer. Mental and level follow the same bounds as <see cref="General"/>.
    /// The cost is paid when a further general is recruited. The starting general is not paid for.
    /// </summary>
    public GeneralOffer(
        string id,
        string name,
        int mental,
        IReadOnlyList<GoodCost> cost,
        int level = 1,
        GeneralAttributes attributes = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (mental < 1 || mental > RuleLimits.MaxStat)
        {
            throw new ArgumentOutOfRangeException(nameof(mental), mental, $"General mental must be from 1 through {RuleLimits.MaxStat}.");
        }

        if (level < 1 || level > RuleLimits.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"General level must be from 1 through {RuleLimits.MaxLevel}.");
        }

        attributes.Validate();
        Id = id;
        Name = name;
        Mental = mental;
        Level = level;
        Attributes = attributes;
        Cost = Copy(cost);
    }

    /// <summary>Content id.</summary>
    public string Id { get; }

    /// <summary>Display name given to each general recruited from this offer.</summary>
    public string Name { get; }

    /// <summary>Mental the general enters with.</summary>
    public int Mental { get; }

    /// <summary>Level the general enters with. One is a new general.</summary>
    public int Level { get; }

    /// <summary>Attributes added to a unit this general commands.</summary>
    public GeneralAttributes Attributes { get; }

    /// <summary>Stock spent to recruit one more general from this offer.</summary>
    public IReadOnlyList<GoodCost> Cost { get; }

    private static GoodCost[] Copy(IReadOnlyList<GoodCost> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Count == 0)
        {
            throw new ArgumentException("A general offer needs a cost.", nameof(source));
        }

        var copy = new GoodCost[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            copy[i] = source[i] ?? throw new ArgumentException("A general cost is missing.", nameof(source));
        }

        return copy;
    }
}
