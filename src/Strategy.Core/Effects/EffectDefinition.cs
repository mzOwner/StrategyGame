using Strategy.Core.Rules;
using Strategy.Core.Stats;

namespace Strategy.Core.Effects;

/// <summary>
/// Immutable effect definition. Duration counts activations of <see cref="Activation"/>,
/// not unrelated match events. Zero duration lasts until the effect is removed.
/// </summary>
public sealed class EffectDefinition
{
    /// <summary>
    /// Creates a definition. When <paramref name="activation"/> is omitted, regeneration listens for its owner's
    /// turn end. Any other type stays dormant until an activation trigger is set.
    /// An explicit <paramref name="trigger"/> overrides that default.
    /// </summary>
    public EffectDefinition(
        string id,
        string name,
        EffectType type,
        EffectTrigger trigger,
        int magnitude,
        int durationTurns,
        EffectScaling scaling,
        ActivationTrigger? activation = null,
        TargetScope targetScope = TargetScope.Carrier,
        int processingPriority = 0,
        StackingPolicy stacking = StackingPolicy.Stack,
        StatModifier? statModifier = null,
        int moraleBonus = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Effect type is not defined.");
        }

        if (!Enum.IsDefined(trigger))
        {
            throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "Effect trigger is not defined.");
        }

        if (activation is ActivationTrigger explicitActivation && !Enum.IsDefined(explicitActivation))
        {
            throw new ArgumentOutOfRangeException(nameof(activation), explicitActivation, "Activation trigger is not defined.");
        }

        if (!Enum.IsDefined(targetScope))
        {
            throw new ArgumentOutOfRangeException(nameof(targetScope), targetScope, "Target scope is not defined.");
        }

        if (!Enum.IsDefined(stacking))
        {
            throw new ArgumentOutOfRangeException(nameof(stacking), stacking, "Stacking policy is not defined.");
        }

        if (magnitude < 0 || magnitude > RuleLimits.MaxMagnitude)
        {
            throw new ArgumentOutOfRangeException(nameof(magnitude), magnitude, $"Magnitude must be from 0 through {RuleLimits.MaxMagnitude}.");
        }

        if (durationTurns < 0 || durationTurns > GameRules.TurnCap)
        {
            throw new ArgumentOutOfRangeException(nameof(durationTurns), durationTurns, $"Duration must be from 0 through {GameRules.TurnCap}.");
        }

        if (scaling.MagnitudePerRank < 0
            || scaling.MagnitudePerRank > RuleLimits.MaxMagnitude
            || scaling.MaxRank < 0
            || scaling.MaxRank > RuleLimits.MaxUpgradeRank)
        {
            throw new ArgumentOutOfRangeException(nameof(scaling), $"Upgrade scaling must stay within {RuleLimits.MaxMagnitude} magnitude and {RuleLimits.MaxUpgradeRank} ranks.");
        }

        if (moraleBonus < -RuleLimits.MaxMoraleBonus || moraleBonus > RuleLimits.MaxMoraleBonus)
        {
            throw new ArgumentOutOfRangeException(nameof(moraleBonus), moraleBonus, $"Morale bonus must be from -{RuleLimits.MaxMoraleBonus} through {RuleLimits.MaxMoraleBonus}.");
        }

        if (type == EffectType.Trigger && trigger == EffectTrigger.None && activation is null or ActivationTrigger.None)
        {
            throw new ArgumentException("A trigger effect requires an activation trigger.", nameof(trigger));
        }

        statModifier?.Validate();

        Id = id;
        Name = name;
        Type = type;
        Trigger = trigger;
        Activation = activation ?? DefaultActivation(type, trigger);
        TargetScope = targetScope;
        Magnitude = magnitude;
        DurationTurns = durationTurns;
        Scaling = scaling;
        ProcessingPriority = processingPriority;
        Stacking = stacking;
        StatModifier = statModifier;
        MoraleBonus = moraleBonus;
    }

    /// <summary>Content id.</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>What the effect does.</summary>
    public EffectType Type { get; }

    /// <summary>Legacy trigger value supplied at construction. <see cref="Activation"/> is the schedule that runs.</summary>
    public EffectTrigger Trigger { get; }

    /// <summary>Event that activates this effect and spends one duration count.</summary>
    public ActivationTrigger Activation { get; }

    /// <summary>Units that receive the payload when <see cref="Activation"/> occurs.</summary>
    public TargetScope TargetScope { get; }

    /// <summary>Base magnitude before upgrade scaling.</summary>
    public int Magnitude { get; }

    /// <summary>Activations remaining when the effect is first applied. Zero means it does not expire.</summary>
    public int DurationTurns { get; }

    /// <summary>Upgrade curve applied to <see cref="Magnitude"/>.</summary>
    public EffectScaling Scaling { get; }

    /// <summary>Lower values resolve before higher values when several effects share an event.</summary>
    public int ProcessingPriority { get; }

    /// <summary>How a later application of the same id combines with one already on the target.</summary>
    public StackingPolicy Stacking { get; }

    /// <summary>Optional signed stat change. Null leaves attributes other than the effect payload unchanged.</summary>
    public StatModifier? StatModifier { get; }

    /// <summary>
    /// Signed steps added to the morale total while this effect is active.
    /// The total is kept when it passes -3 or 2. Effects use the clamped rank. Zero leaves the total unchanged.
    /// </summary>
    public int MoraleBonus { get; }

    /// <summary>True when the effect does not expire on its own.</summary>
    public bool IsPermanent => DurationTurns == 0;

    /// <summary>
    /// Schedule implied by older content. An explicit legacy trigger wins.
    /// Regeneration otherwise ends the owner's turn.
    /// </summary>
    public static ActivationTrigger DefaultActivation(EffectType type, EffectTrigger trigger)
    {
        if (trigger != EffectTrigger.None)
        {
            return trigger switch
            {
                EffectTrigger.TurnStart => ActivationTrigger.PlayerTurnStart,
                EffectTrigger.TurnEnd => ActivationTrigger.PlayerTurnEnd,
                EffectTrigger.DamageTaken => ActivationTrigger.DamageReceived,
                EffectTrigger.DamageDealt => ActivationTrigger.DamageDealt,
                EffectTrigger.SkillCast => ActivationTrigger.AbilityActivation,
                _ => ActivationTrigger.None
            };
        }

        return type == EffectType.Regeneration
            ? ActivationTrigger.OwnerTurnEnd
            : ActivationTrigger.None;
    }
}
