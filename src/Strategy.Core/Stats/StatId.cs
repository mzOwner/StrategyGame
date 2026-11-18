namespace Strategy.Core.Stats;

/// <summary>
/// Attributes that can be named by a configurable stat modifier.
/// Maximum HP is read only while battle stats are initialized.
/// </summary>
public enum StatId
{
    /// <summary>Attack damage.</summary>
    Damage = 0,

    /// <summary>Defense.</summary>
    Defense,

    /// <summary>Accuracy.</summary>
    Accuracy,

    /// <summary>Evasion.</summary>
    Evasion,

    /// <summary>Movement allowance. Terrain entry limits are not this stat.</summary>
    Movement,

    /// <summary>Critical.</summary>
    Critical,

    /// <summary>Mental. Unit attributes do not contribute to it.</summary>
    Mental,

    /// <summary>Conditional passive bonus applied to maximum HP at battle initialization.</summary>
    MaximumHealth
}
