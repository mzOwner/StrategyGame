namespace Strategy.Core.Rules;

/// <summary>
/// Match rules loaded from JSON. Game content stays in data files rather than source constants.
/// </summary>
public sealed class GameRules
{
    /// <summary>Players required to start a match.</summary>
    public int MaxPlayers { get; init; } = 2;

    /// <summary>Turns in a battle. A grant that should last the whole battle uses this many rounds.</summary>
    public const int TurnCap = 999;

    /// <summary>Turns played before the match ends. The counter is one-based.</summary>
    public int MaxTurns { get; init; } = TurnCap;

    /// <summary>
    /// Extra floor for a hit that already dealt damage. Every attack with attacker damage still places at least one.
    /// </summary>
    public int MinimumDamage { get; init; }

    /// <summary>
    /// Added once when the entered hex is adjacent to an enemy. Further enemies around that hex do not add it again.
    /// Zero leaves terrain costs unchanged.
    /// </summary>
    public int EnemyAdjacentMovementCost { get; init; }

    /// <summary>
    /// Percent of maximum health restored to each living unit of an owner when that owner's side ends its window.
    /// Zero restores nothing. The amount rounds to the nearest point. It stops at maximum health and does not revive a defeated unit.
    /// </summary>
    public int HealthRecoveryPercent { get; init; }

    /// <summary>
    /// Seconds one side shares in a multiplayer battle. The window counts them down during that side's action phase.
    /// A campaign battle does not use the clock. The match itself advances by phase, so an automated side does not wait it out.
    /// </summary>
    public int ActionWindowSeconds { get; init; } = 30;

    /// <summary>Throws when a loaded rule cannot describe a match.</summary>
    public void Validate()
    {
        if (MaxPlayers < 1 || MaxPlayers > RuleLimits.MaxPlayers)
        {
            throw new InvalidDataException($"Max players must be from 1 through {RuleLimits.MaxPlayers}.");
        }

        if (MaxTurns < 1 || MaxTurns > TurnCap)
        {
            throw new InvalidDataException($"Max turns must be from 1 through {TurnCap}.");
        }

        if (MinimumDamage < 0 || MinimumDamage > RuleLimits.MaxStat)
        {
            throw new InvalidDataException($"Minimum damage must be from 0 through {RuleLimits.MaxStat}.");
        }

        if (EnemyAdjacentMovementCost < 0 || EnemyAdjacentMovementCost > RuleLimits.MaxMovementCost)
        {
            throw new InvalidDataException($"Enemy adjacent movement cost must be from 0 through {RuleLimits.MaxMovementCost}.");
        }

        if (HealthRecoveryPercent < 0 || HealthRecoveryPercent > 100)
        {
            throw new InvalidDataException("Health recovery percent must be from 0 through 100.");
        }

        if (ActionWindowSeconds < 1 || ActionWindowSeconds > 600)
        {
            throw new InvalidDataException("Action window seconds must be from 1 through 600.");
        }
    }
}
