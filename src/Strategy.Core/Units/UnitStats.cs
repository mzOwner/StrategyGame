namespace Strategy.Core.Units;

/// <summary>
/// Combat and movement attributes. Health changes during a match.
/// Attack is the damage stat. Accuracy, evasion, critical, and mental are stored as integers
/// and are not added into the damage or defense totals.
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
        int mental = 0)
    {
        if (maxHealth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxHealth), maxHealth, "Max health must be at least 1.");
        }

        RequireNonNegative(attack, nameof(attack), "Attack cannot be negative.");
        RequireNonNegative(defense, nameof(defense), "Defense cannot be negative.");
        RequireNonNegative(movement, nameof(movement), "Movement cannot be negative.");
        RequireNonNegative(range, nameof(range), "Range cannot be negative.");
        RequireNonNegative(accuracy, nameof(accuracy), "Accuracy cannot be negative.");
        RequireNonNegative(evasion, nameof(evasion), "Evasion cannot be negative.");
        RequireNonNegative(critical, nameof(critical), "Critical cannot be negative.");
        RequireNonNegative(mental, nameof(mental), "Mental cannot be negative.");

        AttributeHealth = maxHealth;
        MaxHealth = maxHealth;
        Health = maxHealth;
        Attack = attack;
        Defense = defense;
        Movement = movement;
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

    /// <summary>Movement points available on the unit's turn.</summary>
    public int Movement { get; }

    /// <summary>Attack reach in tiles. One reaches an adjacent tile.</summary>
    public int Range { get; }

    /// <summary>Accuracy. Stored on its own and not folded into damage.</summary>
    public int Accuracy { get; }

    /// <summary>Evasion. Stored on its own and not folded into defense.</summary>
    public int Evasion { get; }

    /// <summary>Critical. Stored on its own and not folded into damage.</summary>
    public int Critical { get; }

    /// <summary>Mental. Zero on a unit. A value above zero belongs to a general.</summary>
    public int Mental { get; }

    private static void RequireNonNegative(int value, string name, string message)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, message);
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
