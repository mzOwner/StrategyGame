namespace Strategy.Core.Combat;

/// <summary>
/// Outcome of one attack after mitigation has been applied to the defender.
/// A counterattack is the defender's reply and does not itself contain another reply.
/// </summary>
/// <param name="Damage">Incoming, blocked, and final damage.</param>
/// <param name="DefenderDefeated">True when this attack reduced the defender to zero health.</param>
public readonly record struct AttackResult(DamageResult Damage, bool DefenderDefeated)
{
    /// <summary>True when the defender struck back at the attacker.</summary>
    public bool Countered { get; init; }

    /// <summary>Damage from the counterattack. Empty when <see cref="Countered"/> is false.</summary>
    public DamageResult CounterDamage { get; init; }

    /// <summary>True when the counterattack reduced the original attacker to zero health.</summary>
    public bool AttackerDefeated { get; init; }
}
