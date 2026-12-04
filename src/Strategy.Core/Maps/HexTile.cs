using Strategy.Core.Entities;
using Strategy.Core.Rules;

namespace Strategy.Core.Maps;

/// <summary>One pointy-top hex. Movement cost and passability come from its terrain rules.</summary>
public class HexTile
{
    /// <summary>Creates a hex. Movement cost cannot be negative. Impassable hexes are never entered.</summary>
    public HexTile(HexCoord position, TerrainType terrain, int movementCost, bool passable = true)
    {
        if (movementCost < 0 || movementCost > RuleLimits.MaxMovementCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(movementCost),
                movementCost,
                $"Movement cost must be from 0 through {RuleLimits.MaxMovementCost}.");
        }

        Position = position;
        Terrain = terrain;
        MovementCost = movementCost;
        Passable = passable;
    }

    /// <summary>Axial coordinate of this hex.</summary>
    public HexCoord Position { get; }

    /// <summary>Terrain drawn and used by movement rules.</summary>
    public TerrainType Terrain { get; }

    /// <summary>Movement points spent to enter the hex when it is passable.</summary>
    public int MovementCost { get; }

    /// <summary>False when terrain rules forbid entering this hex, regardless of movement points.</summary>
    public bool Passable { get; }

    /// <summary>Unit occupying the hex, or null when it is empty. Only a match may change this.</summary>
    public EntityId? Occupant { get; internal set; }
}

/// <summary>Battlefield hex. New code can construct <see cref="HexTile"/> directly.</summary>
public sealed class MapTile : HexTile
{
    /// <summary>Creates a hex tile. Movement cost cannot be negative.</summary>
    public MapTile(HexCoord position, TerrainType terrain, int movementCost, bool passable = true)
        : base(position, terrain, movementCost, passable)
    {
    }
}
