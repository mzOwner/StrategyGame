using Strategy.Core.Entities;

namespace Strategy.Ai.Orders;

/// <summary>One decision the tactical commander can send to a match.</summary>
public enum AiOrderKind
{
    /// <summary>Leave the current phase. Start and End have no unit orders.</summary>
    AdvancePhase,

    /// <summary>Spend a movement charge toward an enemy.</summary>
    Move,

    /// <summary>Spend an attack charge on an enemy unit.</summary>
    Attack,

    /// <summary>Spend an attack charge on an enemy building.</summary>
    DestroyBuilding,

    /// <summary>Activate a skill, including a rage charge before an attack.</summary>
    UseSkill,

    /// <summary>Hide on a forest when no closer step or attack is available.</summary>
    Ambush,

    /// <summary>Forfeit the unit's remaining normal activation.</summary>
    Finish
}

/// <summary>
/// A scored order. Higher scores are attempted first.
/// Equal scores keep the earlier unit, so the same battle state always yields the same order.
/// </summary>
public readonly record struct AiOrder(
    AiOrderKind Kind,
    int Score,
    EntityId? ActorId = null,
    EntityId? TargetId = null,
    HexCoord? Destination = null,
    string? SkillId = null);
