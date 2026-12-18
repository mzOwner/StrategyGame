using Strategy.Core.Entities;
using Strategy.Core.Sessions;

namespace Strategy.Ai.Orders;

/// <summary>Sends one order to the match. The match still accepts or rejects it.</summary>
internal static class OrderExecutor
{
    public static bool Execute(Match match, AiOrder order)
    {
        switch (order.Kind)
        {
            case AiOrderKind.AdvancePhase:
                return match.TryAdvancePhase();
            case AiOrderKind.Move when order.ActorId is EntityId mover && order.Destination is HexCoord destination:
                return match.TryMoveUnit(mover, destination);
            case AiOrderKind.Attack when order.ActorId is EntityId attacker && order.TargetId is EntityId defender:
                return match.TryAttack(attacker, defender, out _);
            case AiOrderKind.DestroyBuilding when order.ActorId is EntityId attacker && order.TargetId is EntityId building:
                return match.TryDestroyBuilding(attacker, building);
            case AiOrderKind.UseSkill when order.ActorId is EntityId caster && order.TargetId is EntityId target && order.SkillId is string skillId:
                return match.TryUseSkill(caster, skillId, target);
            case AiOrderKind.Ambush when order.ActorId is EntityId hidden:
                return match.TryEnterAmbush(hidden);
            case AiOrderKind.Finish when order.ActorId is EntityId finished:
                return match.TryFinishActivation(finished);
            default:
                return false;
        }
    }
}
