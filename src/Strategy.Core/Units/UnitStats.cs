using Strategy.Core.Rules;

namespace Strategy.Core.Units;

/// <summary>
/// Combat and movement attributes. Health changes during a match.
/// Attack is the damage stat. Accuracy, evasion, critical, and mental are stored as integers
/// and are not added into the attack or defense totals.
/// </summary>
public sealed class UnitStats
{
    /// <summary>
    /// Creates a stat block and sets current health to <paramref name="maxHealth"/>.
    /// Every stat is an integer and cannot be negative. A unit's mental is zero;
    /// mental above zero belongs on a <see cref="General"/>.
    /// </summary>
    public UnitStats(
        int maxHealth,
        int attack,
        int defense,
        int movement,
        int range,
        int accuracy = 0,
        int evasion = 0,
        int critical = 0,
        int mental = 0,
        int minimumRange = 0)
    {
        if (maxHealth < 1 || maxHealth > RuleLimits.MaxHealth)
        {
            throw new ArgumentOutOfRangeException(nameof(maxHealth), maxHealth, $"Max health must be from 1 through {RuleLimits.MaxHealth}.");
        }

        RequireStat(attack, nameof(attack), "Attack");
        RequireStat(defense, nameof(defense), "Defense");
        RequireStat(movement, nameof(movement), "Movement");
        RequireStat(range, nameof(range), "Range");
        RequireStat(minimumRange, nameof(minimumRange), "Minimum range");
        RequireStat(accuracy, nameof(accuracy), "Accuracy");
        RequireStat(evasion, nameof(evasion), "Evasion");
        RequireStat(critical, nameof(critical), "Critical");
        RequireStat(mental, nameof(mental), "Mental");
        if (minimumRange > range)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumRange), minimumRange, "Minimum range cannot pass maximum range.");
        }

        AttributeHealth = maxHealth;
        MaxHealth = maxHealth;
        Health = maxHealth;
        Attack = attack;
        Defense = defense;
        Movement = movement;
        MinimumRange = minimumRange;
        Range = range;
        Accuracy = accuracy;
        Evasion = evasion;
        Critical = critical;
        Mental = mental;
    }

    /// <summary>Current health. Zero means the unit is defeated. It cannot exceed <see cref="MaxHealth"/>.</summary>
    public int Health { get; private set; }

    /// <summary>Unit HP attribute. General, item, and passive bonuses are not included.</summary>
    public int AttributeHealth { get; }

    /// <summary>
    /// Upper bound for healing. Before battle initialization this is <see cref="AttributeHealth"/>.
    /// After initialization it is the fixed battle maximum and does not change.
    /// </summary>
    public int MaxHealth { get; private set; }

    /// <summary>True after battle initialization has stored the fixed maximum HP.</summary>
    public bool HasBattleMaximum { get; private set; }

    /// <summary>Base attack contributed to raw damage.</summary>
    public int Attack { get; }

    /// <summary>Base damage prevented before equipment and effects.</summary>
    public int Defense { get; }

    /// <summary>Movement points available on the unit's turn. Entering a tile spends that tile's cost.</summary>
    public int Movement { get; }

    /// <summary>Nearest hex an attack can reach. Zero includes the unit's own hex.</summary>
    public int MinimumRange { get; }

    /// <summary>Farthest hex an attack can reach. A shot lands only from <see cref="MinimumRange"/> through this value.</summary>
    public int Range { get; }

    /// <summary>Accuracy. Stored on its own and not folded into damage.</summary>
    public int Accuracy { get; }

    /// <summary>Evasion. The chance to be hit weighs accuracy 3 against evasion 2, held from 5 through 95 percent. It is not part of the damage.</summary>
    public int Evasion { get; }

    /// <summary>Critical. The crit chance weighs the attacker 2 against the defender 3. A landed crit still adds the unweighted share of damage.</summary>
    public int Critical { get; }

    /// <summary>Mental. Zero on a unit. A value above zero belongs to a general.</summary>
    public int Mental { get; }

    private static void RequireStat(int value, string name, string label)
    {
        if (value < 0 || value > RuleLimits.MaxStat)
        {
            throw new ArgumentOutOfRangeException(name, value, $"{label} must be from 0 through {RuleLimits.MaxStat}.");
        }
    }

    internal void SetHealth(int health)
    {
        if (health < 0 || health > MaxHealth)
        {
            throw new ArgumentOutOfRangeException(nameof(health), health, "Health must stay within 0 and max health.");
        }

        Health = health;
    }

    /// <summary>
    /// Stores the battle maximum once. A living unit keeps the same missing health it had before initialization.
    /// </summary>
    internal void InitializeBattleHealth(int maximum)
    {
        if (HasBattleMaximum)
        {
            throw new InvalidOperationException("Maximum HP is fixed for this battle.");
        }

        if (maximum < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximum), maximum, "Maximum HP must be at least 1.");
        }

        int deficit = Health > 0 ? Math.Max(0, AttributeHealth - Health) : 0;
        MaxHealth = maximum;
        HasBattleMaximum = true;
        if (Health > 0)
        {
            Health = Math.Min(maximum, Math.Max(0, maximum - deficit));
        }
    }

    /// <summary>Drops an initialization that a rejected placement has to undo.</summary>
    internal void RevertBattleHealth()
    {
        if (!HasBattleMaximum)
        {
            return;
        }

        int deficit = Health > 0 ? Math.Max(0, MaxHealth - Health) : 0;
        MaxHealth = AttributeHealth;
        HasBattleMaximum = false;
        if (Health > 0)
        {
            Health = Math.Max(0, AttributeHealth - Math.Min(deficit, AttributeHealth));
        }
    }
}
