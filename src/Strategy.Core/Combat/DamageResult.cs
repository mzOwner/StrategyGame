namespace Strategy.Core.Combat;

/// <summary>
/// One mitigation result. Blocked damage never exceeds incoming damage.
/// </summary>
public readonly record struct DamageResult(int IncomingDamage, int BlockedDamage, int FinalDamage);
