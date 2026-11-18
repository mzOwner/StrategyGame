using Strategy.Core.Entities;

namespace Strategy.Core.Effects;

/// <summary>
/// One payload produced by resolving an event.
/// Activations are already ordered by processing priority, then placement, then application order.
/// </summary>
public readonly record struct EffectActivation(
    EntityId SourceId,
    EntityId TargetId,
    string EffectId,
    EffectType Type,
    int Magnitude,
    int ProcessingPriority);
