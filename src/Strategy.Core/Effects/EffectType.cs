namespace Strategy.Core.Effects;

/// <summary>
/// What an effect does when it activates or while a rule queries it.
/// The activation trigger, not this value, decides when that happens.
/// </summary>
public enum EffectType
{
    /// <summary>Standing modifier. Rules query it; activation does not deal damage or healing.</summary>
    Passive,

    /// <summary>Modifier that remains queryable while its duration has activations left.</summary>
    Active,

    /// <summary>Deals its magnitude as damage to the resolved targets.</summary>
    DamageOverTime,

    /// <summary>Adds its magnitude to damage block while it is active.</summary>
    Mitigation,

    /// <summary>Heals its magnitude on the resolved targets.</summary>
    Regeneration,

    /// <summary>Contributes its magnitude when its activation trigger is raised.</summary>
    Trigger
}
