using Strategy.Core.Entities;

namespace Strategy.Core.Buildings;

/// <summary>
/// A structure on one hex. Every building holds that hex, so no unit can enter it.
/// A shot does not stop on a building. An attack can destroy any enemy building.
/// </summary>
public sealed class Building : Entity
{
    /// <summary>Creates a building. The match assigns its hex when it is placed.</summary>
    public Building(EntityId id, BuildingKind kind, int ownerId)
        : base(id, NameFor(kind))
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Building kind is not defined.");
        }

        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        Kind = kind;
        OwnerId = ownerId;
    }

    /// <summary>Which structure this is.</summary>
    public BuildingKind Kind { get; }

    /// <summary>Zero-based index of the player who owns this building.</summary>
    public int OwnerId { get; }

    /// <summary>Hex this building holds. The match sets it during placement.</summary>
    public HexCoord Position { get; internal set; }

    private static string NameFor(BuildingKind kind)
    {
        return kind switch
        {
            BuildingKind.Base => "Base",
            BuildingKind.Tower => "Tower",
            BuildingKind.Wall => "Wall",
            BuildingKind.Supply => "Supply",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Building kind is not defined.")
        };
    }
}
