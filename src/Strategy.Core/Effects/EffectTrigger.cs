namespace Strategy.Core.Effects;

/// <summary>
/// Legacy content trigger. New definitions should set <see cref="ActivationTrigger"/>.
/// These values still load from existing JSON and map onto an activation trigger.
/// </summary>
public enum EffectTrigger
{
    /// <summary>The effect is not listening for an event.</summary>
    None = 0,

    /// <summary>Raised at the start of a turn, before actions.</summary>
    TurnStart,

    /// <summary>Raised at the end of a turn, before durations tick down.</summary>
    TurnEnd,

    /// <summary>Raised on the unit that received damage.</summary>
    DamageTaken,

    /// <summary>Raised on the unit that dealt damage.</summary>
    DamageDealt,

    /// <summary>Raised when a skill is resolved.</summary>
    SkillCast
}
