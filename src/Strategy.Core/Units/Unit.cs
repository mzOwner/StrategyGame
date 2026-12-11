using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Rules;
using Strategy.Core.Skills;
using Strategy.Core.Stats;

namespace Strategy.Core.Units;

/// <summary>
/// A unit on the battlefield. Health changes only through <see cref="ApplyDamage"/> and <see cref="Heal"/>.
/// </summary>
public sealed class Unit : Entity
{
    private readonly List<Item> _items = [];
    private readonly List<Skill> _skills = [];

    /// <summary>
    /// Creates a unit controlled by <paramref name="ownerId"/>.
    /// <paramref name="level"/> is the level it enters a battle with. A new unit is level 1.
    /// <paramref name="unitClass"/> is the arm it belongs to. Content always sets it. A unit built for a test may omit it.
    /// <paramref name="rank"/> is the permanent grade. A new unit is <see cref="UnitRank.Recruit"/>.
    /// </summary>
    public Unit(EntityId id, string unitTypeId, string name, UnitStats stats, int ownerId, int level = 1, UnitClass? unitClass = null, UnitRank rank = UnitRank.Recruit)
        : base(id, name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitTypeId);
        ArgumentNullException.ThrowIfNull(stats);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (level < 1 || level > RuleLimits.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Unit level must be from 1 through {RuleLimits.MaxLevel}.");
        }

        if (unitClass is UnitClass defined && !Enum.IsDefined(defined))
        {
            throw new ArgumentOutOfRangeException(nameof(unitClass), unitClass, "Unit class is not defined.");
        }

        if (!Enum.IsDefined(rank))
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Unit rank must be from Recruit through Legend.");
        }

        if (stats.Mental != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stats), stats.Mental, "Unit mental is zero. Mental above zero belongs to a general.");
        }

        UnitTypeId = unitTypeId;
        Class = unitClass;
        Stats = stats;
        OwnerId = ownerId;
        Level = level;
        Rank = rank;
    }

    /// <summary>Content id of the unit type, such as "light-infantry".</summary>
    public string UnitTypeId { get; }

    /// <summary>Arm this unit belongs to. Null when the unit was built without a class.</summary>
    public UnitClass? Class { get; }

    /// <summary>Health and base combat attributes.</summary>
    public UnitStats Stats { get; }

    /// <summary>Zero-based index of the player that controls the unit.</summary>
    public int OwnerId { get; }

    /// <summary>Level this unit brings into a battle. Experience reads it and does not change it.</summary>
    public int Level { get; }

    /// <summary>Permanent grade. It is separate from morale rank. A battle does not change it.</summary>
    public UnitRank Rank { get; }

    /// <summary>Experience this unit has earned. It also counts toward the user's level.</summary>
    public int Experience { get; private set; }

    /// <summary>General appointed before battle initialization. Null adds no general attributes.</summary>
    public General? General { get; private set; }

    /// <summary>Base stats and maximum HP captured when the unit entered a battle.</summary>
    internal StatSheet? BattleStats { get; private set; }

    /// <summary>Hex occupied by the unit. Only a match may change this.</summary>
    public HexCoord Position { get; internal set; }

    /// <summary>Equipped items. Each slot holds at most one item.</summary>
    public IReadOnlyList<Item> Items => _items;

    /// <summary>Skills known by the unit.</summary>
    public IReadOnlyList<Skill> Skills => _skills;

    /// <summary>True while health is above zero. Healing does not revive a defeated unit.</summary>
    public bool IsAlive => Stats.Health > 0;

    /// <summary>
    /// Appoints the general whose attributes enter this unit's base stats.
    /// Appointment is rejected once battle initialization has fixed those stats.
    /// </summary>
    public void Appoint(General general)
    {
        ArgumentNullException.ThrowIfNull(general);
        if (general.OwnerId != OwnerId)
        {
            throw new ArgumentException("A general commands units of the same owner.", nameof(general));
        }

        if (Stats.HasBattleMaximum)
        {
            throw new InvalidOperationException("Base stats are fixed once the battle has started.");
        }

        General = general;
    }

    /// <summary>Adds experience this unit earned. The amount cannot be negative.</summary>
    public void AddExperience(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Experience cannot be negative.");
        }

        Experience = RuleLimits.SaturatingAdd(Experience, amount);
    }

    /// <summary>
    /// Clears the appointed general. The general is unchanged and can be appointed again.
    /// Relief is rejected once battle initialization has fixed the unit's base stats.
    /// </summary>
    public void Relieve()
    {
        if (Stats.HasBattleMaximum)
        {
            throw new InvalidOperationException("Base stats are fixed once the battle has started.");
        }

        General = null;
    }

    internal void BindBattleStats(StatSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        BattleStats = sheet;
    }

    internal void ClearBattleStats()
    {
        BattleStats = null;
    }

    /// <summary>Sum of attack bonuses from equipped items.</summary>
    public int AttackBonus => _items.Sum(item => item.AttackBonus);

    /// <summary>Sum of defense bonuses from equipped items.</summary>
    public int DefenseBonus => _items.Sum(item => item.DefenseBonus);

    /// <summary>
    /// Equips an item. Item definitions are immutable and may be shared, but one unit cannot fill a slot twice.
    /// </summary>
    public void Equip(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_items.Any(existing => existing.Slot == item.Slot))
        {
            throw new InvalidOperationException($"The {item.Slot} slot is already occupied.");
        }

        _items.Add(item);
    }

    /// <summary>Teaches a skill. A unit cannot learn the same skill twice.</summary>
    public void Learn(Skill skill)
    {
        ArgumentNullException.ThrowIfNull(skill);
        if (_skills.Any(existing => existing.Id == skill.Id))
        {
            throw new InvalidOperationException($"The unit already knows '{skill.Id}'.");
        }

        _skills.Add(skill);
    }

    /// <summary>
    /// Reduces health by <paramref name="amount"/>. Health does not fall below zero,
    /// and a defeated unit ignores further damage.
    /// </summary>
    public void ApplyDamage(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Damage cannot be negative.");
        }

        if (amount == 0 || !IsAlive)
        {
            return;
        }

        Stats.SetHealth(Math.Max(0, Stats.Health - amount));
    }

    /// <summary>
    /// Restores health up to max health. A defeated unit stays defeated.
    /// </summary>
    public void Heal(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Healing cannot be negative.");
        }

        if (amount == 0 || !IsAlive)
        {
            return;
        }

        Stats.SetHealth(Math.Min(Stats.MaxHealth, Stats.Health + amount));
    }
}
