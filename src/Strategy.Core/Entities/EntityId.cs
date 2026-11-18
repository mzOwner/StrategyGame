using System.Globalization;

namespace Strategy.Core.Entities;

/// <summary>
/// Stable identity for an object in one match. Zero is reserved for <see cref="None"/>.
/// </summary>
public readonly record struct EntityId(int Value)
{
    /// <summary>An identity that has not been issued.</summary>
    public static EntityId None { get; } = new(0);

    /// <inheritdoc />
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
