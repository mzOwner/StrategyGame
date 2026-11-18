namespace Strategy.Core.Stats;

/// <summary>
/// Which separated bucket a stat modifier contributes to.
/// Unspecified follows the effect type: passives stay passive, and every other type is an effect.
/// </summary>
public enum ModifierLayer
{
    /// <summary>Choose the bucket from the effect type.</summary>
    Unspecified = 0,

    /// <summary>Conditional or standing passive bonus.</summary>
    Passive,

    /// <summary>Timed stat change. A positive amount is a buff and a negative amount is a debuff.</summary>
    Effect,

    /// <summary>Modifier granted as morale rather than as a generic effect.</summary>
    Morale
}
