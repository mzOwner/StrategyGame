namespace Strategy.Core.Effects;

/// <summary>
/// Healing and damage produced by one turn-start or turn-end pass.
/// The caller applies them. Query-only effects are not included.
/// </summary>
public readonly record struct EffectTick(int Healing, int Damage);
