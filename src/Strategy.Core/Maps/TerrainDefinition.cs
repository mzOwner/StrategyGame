using Strategy.Core.Rules;

namespace Strategy.Core.Maps;

/// <summary>
/// Data-driven rules for one terrain type.
/// Bonuses and penalties are magnitudes supplied by content. This type only stores them.
/// Maps may still override the movement cost of a single hex.
/// A mountain costs 999 movement, so a unit cannot enter it.
/// </summary>
public sealed class TerrainDefinition
{
    /// <summary>
    /// Creates a terrain rule. Costs and bonuses cannot be negative.
    /// A stat penalty percent removes that percent of damage, defense, accuracy, evasion, and critical.
    /// It is not a flat subtraction and it does not change morale.
    /// Naval morale replaces the occupied modifier for a naval unit, so a naval unit skips that percent.
    /// Effect ranks still clamp to -3 through 2.
    /// </summary>
    public TerrainDefinition(
        TerrainType terrain,
        int movementCost,
        bool passable,
        int outgoingDamage = 0,
        int armor = 0,
        int statPenaltyPercent = 0,
        int navalMorale = 0,
        int? maxHexDistance = null,
        string? navalPassiveId = null)
    {
        if (!Enum.IsDefined(terrain))
        {
            throw new ArgumentOutOfRangeException(nameof(terrain), terrain, "Terrain type is not defined.");
        }

        if (movementCost < 0 || movementCost > RuleLimits.MaxMovementCost)
        {
            throw new ArgumentOutOfRangeException(
                nameof(movementCost),
                movementCost,
                $"Movement cost must be from 0 through {RuleLimits.MaxMovementCost}.");
        }

        RequireBounded(outgoingDamage, RuleLimits.MaxTerrainBonus, nameof(outgoingDamage));
        RequireBounded(armor, RuleLimits.MaxTerrainBonus, nameof(armor));
        RequireNonNegative(statPenaltyPercent, nameof(statPenaltyPercent));
        if (statPenaltyPercent > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(statPenaltyPercent), statPenaltyPercent, "Stat penalty percent cannot exceed 100.");
        }

        RequireBounded(navalMorale, RuleLimits.MaxMoraleBonus, nameof(navalMorale));
        if (maxHexDistance is < 0 or > RuleLimits.MaxRange)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxHexDistance),
                maxHexDistance,
                $"Hex distance must be from 0 through {RuleLimits.MaxRange}.");
        }

        Terrain = terrain;
        MovementCost = movementCost;
        Passable = passable;
        OccupiedModifier = new TerrainModifier(
            outgoingDamage,
            armor,
            0,
            0,
            0,
            0,
            0,
            0,
            statPenaltyPercent);
        NavalModifier = new TerrainModifier(0, 0, 0, 0, 0, 0, 0, navalMorale);
        MaxHexDistance = maxHexDistance;
        NavalPassiveId = string.IsNullOrWhiteSpace(navalPassiveId) ? null : navalPassiveId;
    }

    /// <summary>Terrain these rules describe.</summary>
    public TerrainType Terrain { get; }

    /// <summary>Default movement points spent to enter a passable hex of this terrain.</summary>
    public int MovementCost { get; }

    /// <summary>False when content forbids entry. A mountain stays passable and costs 999 movement.</summary>
    public bool Passable { get; }

    /// <summary>Modifiers for a unit standing on this terrain without the naval exception.</summary>
    public TerrainModifier OccupiedModifier { get; }

    /// <summary>Modifiers that replace <see cref="OccupiedModifier"/> for a naval unit on water.</summary>
    public TerrainModifier NavalModifier { get; }

    /// <summary>
    /// Maximum hex distance a non-naval unit may operate across this terrain in one move.
    /// Null means the terrain does not add a distance cap. This is cube distance, not movement cost.
    /// </summary>
    public int? MaxHexDistance { get; }

    /// <summary>Passive effect id that marks a unit as naval. Null when this terrain does not name one.</summary>
    public string? NavalPassiveId { get; }

    /// <summary>
    /// Built-in rules used when content does not replace a terrain.
    /// Combat magnitudes stay at zero until content supplies them. Water keeps the two-hex operating cap.
    /// </summary>
    public static IReadOnlyList<TerrainDefinition> Defaults { get; } =
    [
        new(TerrainType.Mountain, GameRules.TurnCap, passable: true),
        new(TerrainType.Hill, 1, passable: true),
        new(TerrainType.Forest, 1, passable: true),
        new(TerrainType.Plain, 1, passable: true),
        new(TerrainType.Water, 1, passable: true, maxHexDistance: 2, navalPassiveId: "naval")
    ];

    private static void RequireNonNegative(int value, string name)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, "Terrain magnitudes cannot be negative.");
        }
    }

    private static void RequireBounded(int value, int max, string name)
    {
        if (value < 0 || value > max)
        {
            throw new ArgumentOutOfRangeException(name, value, $"Terrain magnitudes must be from 0 through {max}.");
        }
    }
}

/// <summary>Terrain rules keyed by <see cref="TerrainType"/>.</summary>
public sealed class TerrainLibrary
{
    private readonly Dictionary<TerrainType, TerrainDefinition> _definitions = [];

    /// <summary>Starts from <see cref="TerrainDefinition.Defaults"/>.</summary>
    public TerrainLibrary()
    {
        foreach (TerrainDefinition definition in TerrainDefinition.Defaults)
        {
            _definitions[definition.Terrain] = definition;
        }
    }

    /// <summary>Replaces the rule for one terrain.</summary>
    public void Set(TerrainDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _definitions[definition.Terrain] = definition;
    }

    /// <summary>Rules for <paramref name="terrain"/>, or a passable cost of 1 when it was never defined.</summary>
    public TerrainDefinition Get(TerrainType terrain)
    {
        if (_definitions.TryGetValue(terrain, out TerrainDefinition? definition))
        {
            return definition;
        }

        return terrain == TerrainType.Mountain
            ? new TerrainDefinition(terrain, GameRules.TurnCap, passable: true)
            : new TerrainDefinition(terrain, 1, passable: true);
    }
}
