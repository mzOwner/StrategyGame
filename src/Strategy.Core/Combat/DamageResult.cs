namespace Strategy.Core.Combat;

/// <summary>
/// One mitigation result. Blocked damage never exceeds incoming damage.
/// </summary>
public readonly record struct DamageResult(int IncomingDamage, int BlockedDamage, int FinalDamage)
{
    /// <summary>True when evasion avoided the attack.</summary>
    public bool Evaded { get; init; }

    /// <summary>True when the critical roll added damage.</summary>
    public bool Critical { get; init; }
}
