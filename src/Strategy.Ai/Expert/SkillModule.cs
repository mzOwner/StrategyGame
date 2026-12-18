using Strategy.Ai;
using Strategy.Ai.Orders;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>
/// Charges a rage skill when the boosted blow becomes a kill or turns a refused trade into a safe one.
/// A full gauge with no change in the blow is left unspent.
/// </summary>
internal sealed class SkillModule : IOrderModule
{
    public void Contribute(List<AiOrder> orders, Match match, Unit unit, PositionReading reading)
    {
        if (unit.General?.ActiveSkill is not Skill generalSkill
            || RageSkill(unit) is not Skill active
            || active.AttackPercent <= 100
            || match.GetChargedActiveSkill(unit.Id) is not null)
        {
            return;
        }

        int capacity = match.GetRageCapacity(unit.Id);
        if (capacity < 1 || match.GetRage(unit.Id) < capacity || !match.HasAttackAction(unit.Id))
        {
            return;
        }

        Blow plain = ExchangeJudge.BestBlow(match, unit, unit.Position, percent: 100, reading, target => CanFocus(match, unit, generalSkill, target));
        Blow boosted = ExchangeJudge.BestBlow(match, unit, unit.Position, active.AttackPercent, reading, target => CanFocus(match, unit, generalSkill, target));
        bool createsKill = boosted.Kills && !plain.Kills && boosted.Score > 0;
        bool savesTrade = plain.Score == 0 && boosted.Score > 0;
        if (!createsKill && !savesTrade)
        {
            return;
        }

        orders.Add(new AiOrder(AiOrderKind.UseSkill, 3200 + boosted.Score, unit.Id, boosted.Target, SkillId: active.Id));
    }

    private static Skill? RageSkill(Unit unit)
    {
        foreach (Skill skill in unit.Skills)
        {
            if (skill.Kind == SkillKind.Active)
            {
                return skill;
            }
        }

        return null;
    }

    private static bool CanFocus(Match match, Unit caster, Skill skill, Unit target)
    {
        if (!target.IsAlive || !match.IsWithinSkillRange(caster.Id, skill, target.Position))
        {
            return false;
        }

        if (!match.IsWithinAttackRange(caster.Id, target.Position))
        {
            return false;
        }

        return skill.Target switch
        {
            SkillTarget.Self => target.Id == caster.Id,
            SkillTarget.SingleAlly or SkillTarget.Area => match.SameSide(target.OwnerId, caster.OwnerId),
            SkillTarget.SingleEnemy => !match.SameSide(target.OwnerId, caster.OwnerId),
            _ => false
        };
    }
}
