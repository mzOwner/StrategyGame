using Strategy.Core.Rules;

namespace Strategy.Core.Items;

/// <summary>
/// Immutable item definition. The same instance may be shared by every unit created from a type.
/// </summary>
public sealed class Item
{
    /// <summary>Creates an item. Every bonus cannot be negative. Omitted bonuses add nothing.</summary>
    public Item(
        string id,
        string name,
        EquipmentSlot slot,
        int attackBonus,
        int defenseBonus,
        int healthBonus = 0,
        int accuracyBonus = 0,
        int evasionBonus = 0,
        int movementBonus = 0,
        int criticalBonus = 0,
        int mentalBonus = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        RequireBonus(attackBonus, RuleLimits.MaxStat, nameof(attackBonus));
        RequireBonus(defenseBonus, RuleLimits.MaxStat, nameof(defenseBonus));
        RequireBonus(healthBonus, RuleLimits.MaxHealth, nameof(healthBonus));
        RequireBonus(accuracyBonus, RuleLimits.MaxStat, nameof(accuracyBonus));
        RequireBonus(evasionBonus, RuleLimits.MaxStat, nameof(evasionBonus));
        RequireBonus(movementBonus, RuleLimits.MaxStat, nameof(movementBonus));
        RequireBonus(criticalBonus, RuleLimits.MaxStat, nameof(criticalBonus));
        RequireBonus(mentalBonus, RuleLimits.MaxStat, nameof(mentalBonus));

        Id = id;
        Name = name;
        Slot = slot;
        AttackBonus = attackBonus;
        DefenseBonus = defenseBonus;
        HealthBonus = healthBonus;
        AccuracyBonus = accuracyBonus;
        EvasionBonus = evasionBonus;
        MovementBonus = movementBonus;
        CriticalBonus = criticalBonus;
        MentalBonus = mentalBonus;
    }

    /// <summary>Content id.</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Slot this item occupies.</summary>
    public EquipmentSlot Slot { get; }

    /// <summary>Added to the bearer's attack.</summary>
    public int AttackBonus { get; }

    /// <summary>Added to the bearer's defense.</summary>
    public int DefenseBonus { get; }

    /// <summary>Added to maximum HP at battle initialization.</summary>
    public int HealthBonus { get; }

    /// <summary>Added to the bearer's accuracy.</summary>
    public int AccuracyBonus { get; }

    /// <summary>Added to the bearer's evasion.</summary>
    public int EvasionBonus { get; }

    /// <summary>Added to the bearer's movement.</summary>
    public int MovementBonus { get; }

    /// <summary>Added to the bearer's critical.</summary>
    public int CriticalBonus { get; }

    /// <summary>Added to battle mental. The unit's own mental attribute is not used.</summary>
    public int MentalBonus { get; }

    private static void RequireBonus(int value, int max, string name)
    {
        if (value < 0 || value > max)
        {
            throw new ArgumentOutOfRangeException(name, value, $"Item bonus must be from 0 through {max}.");
        }
    }
}
