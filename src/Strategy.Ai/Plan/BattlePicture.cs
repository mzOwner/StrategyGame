using Strategy.Core.Entities;

namespace Strategy.Ai.Plan;

/// <summary>What one unit is for during this look at the battle.</summary>
public enum BattleRole
{
    /// <summary>Close with the side's priority enemy and strike it.</summary>
    Press,

    /// <summary>Break an enemy supply building that is closer than the fight.</summary>
    Raid,

    /// <summary>The lead stays put while another unit is already closer to the priority enemy.</summary>
    Guard,

    /// <summary>Fall back to a friendly base while the side is outmatched.</summary>
    Screen
}

/// <summary>One unit's job and the hex that job is trying to reach.</summary>
public readonly record struct UnitAssignment(EntityId UnitId, BattleRole Role, HexCoord Goal);

/// <summary>
/// The active side's reading of the battle.
/// Every living unit of that side has one assignment, and the side shares one priority enemy when one is visible.
/// </summary>
public sealed class BattlePicture
{
    private readonly Dictionary<EntityId, UnitAssignment> _byUnit;

    /// <summary>Creates a picture. Assignments are stored in unit-id order.</summary>
    public BattlePicture(int ownerId, BattleIntent intent, EntityId? priorityTargetId, IReadOnlyList<UnitAssignment> assignments)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        OwnerId = ownerId;
        Intent = intent;
        Doctrine = intent.Doctrine;
        PriorityTargetId = priorityTargetId;
        Assignments = assignments;
        _byUnit = new Dictionary<EntityId, UnitAssignment>(assignments.Count);
        foreach (UnitAssignment assignment in assignments)
        {
            _byUnit[assignment.UnitId] = assignment;
        }
    }

    /// <summary>The side this picture was drawn for.</summary>
    public int OwnerId { get; }

    /// <summary>The stance and the fighting power compared when it was chosen.</summary>
    public BattleIntent Intent { get; }

    /// <summary>The stance chosen for this side before the unit jobs were assigned.</summary>
    public BattleDoctrine Doctrine { get; }

    /// <summary>The enemy unit the side is trying to defeat. Null when no enemy unit is visible.</summary>
    public EntityId? PriorityTargetId { get; }

    /// <summary>One assignment per living unit of <see cref="OwnerId"/> that is still under orders.</summary>
    public IReadOnlyList<UnitAssignment> Assignments { get; }

    /// <summary>The job for this unit, or null when this picture did not assign one.</summary>
    public UnitAssignment? AssignmentFor(EntityId unitId)
    {
        return _byUnit.TryGetValue(unitId, out UnitAssignment assignment) ? assignment : null;
    }
}
