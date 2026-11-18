namespace Strategy.Core.Rules;

/// <summary>
/// Match rules loaded from JSON. Game content stays in data files rather than source constants.
/// </summary>
public sealed class GameRules
{
    /// <summary>Players required to start a match.</summary>
    public int MaxPlayers { get; init; } = 2;

    /// <summary>Turns played before the match ends. The counter is one-based.</summary>
    public int MaxTurns { get; init; } = 50;

    /// <summary>
    /// Extra floor for a hit that already dealt damage. Every attack with attacker damage still places at least one.
    /// </summary>
    public int MinimumDamage { get; init; }

    /// <summary>
    /// Added once when the entered hex is adjacent to an enemy. Further enemies around that hex do not add it again.
    /// Zero leaves terrain costs unchanged.
    /// </summary>
    public int EnemyAdjacentMovementCost { get; init; }

    /// <summary>Throws when a loaded rule cannot describe a match.</summary>
    public void Validate()
    {
        if (MaxPlayers < 1)
        {
            throw new InvalidDataException("Max players must be at least 1.");
        }

        if (MaxTurns < 1)
        {
            throw new InvalidDataException("Max turns must be at least 1.");
        }

        if (MinimumDamage < 0)
        {
            throw new InvalidDataException("Minimum damage cannot be negative.");
        }

        if (EnemyAdjacentMovementCost < 0)
        {
            throw new InvalidDataException("Enemy adjacent movement cost cannot be negative.");
        }
    }
}
