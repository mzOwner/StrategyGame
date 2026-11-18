namespace Strategy.Core.Combat;

/// <summary>
/// Attack and block for one unit before any attack is resolved.
/// Both numbers come from <see cref="CombatResolver"/> so a view cannot keep a second formula.
/// Accuracy, evasion, and critical are that unit's combat values on the occupied hex.
/// Morale is the unit's total. Rage is the gauge filled by mental up to the general's level.
/// </summary>
public readonly record struct CombatPreview(int Attack, int Block)
{
    /// <summary>Evasion used if this unit is attacked on its current hex.</summary>
    public int Evasion { get; init; }

    /// <summary>Accuracy used if this unit attacks from its current hex.</summary>
    public int Accuracy { get; init; }

    /// <summary>Critical used if this unit attacks from its current hex.</summary>
    public int Critical { get; init; }

    /// <summary>Morale total for this unit. Effects use the rank clamped to -3 through 2, and that rank also shifts mental.</summary>
    public int Morale { get; init; }

    /// <summary>Rage currently stored. It fills toward <see cref="RageCapacity"/>.</summary>
    public int Rage { get; init; }

    /// <summary>Rage this unit can hold. Zero when no general is assigned. Otherwise the general's level.</summary>
    public int RageCapacity { get; init; }
}
