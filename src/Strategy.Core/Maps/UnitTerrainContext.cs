using Strategy.Core.Units;

namespace Strategy.Core.Maps;

/// <summary>
/// The terrain a unit is standing on, resolved from that hex.
/// Moving the unit produces a new context. Nothing here is cached on the unit.
/// </summary>
public sealed class UnitTerrainContext
{
    /// <summary>Creates the context for one occupied hex.</summary>
    public UnitTerrainContext(
        Unit unit,
        HexCoord position,
        TerrainDefinition definition,
        bool hasNaval,
        TerrainModifier modifier)
    {
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(definition);
        Unit = unit;
        Position = position;
        Definition = definition;
        HasNaval = hasNaval;
        Modifier = modifier;
    }

    /// <summary>Unit whose hex was resolved.</summary>
    public Unit Unit { get; }

    /// <summary>Hex the modifier was calculated from.</summary>
    public HexCoord Position { get; }

    /// <summary>Rules for that hex.</summary>
    public TerrainDefinition Definition { get; }

    /// <summary>True when the unit has the naval passive named by the water rules.</summary>
    public bool HasNaval { get; }

    /// <summary>Combat deltas for this hex and this unit.</summary>
    public TerrainModifier Modifier { get; }
}
