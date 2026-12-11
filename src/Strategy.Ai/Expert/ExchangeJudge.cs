using Strategy.Core.Combat;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Skills;
using Strategy.Core.Stats;
using Strategy.Core.Units;

namespace Strategy.Ai.Expert;

/// <summary>
/// Measures one exchange with the combat curves.
/// A charged rage skill scales the attack. A counter is included only when the defender would still be standing.
/// </summary>
internal static class ExchangeJudge
{
    public static Blow BestBlow(Match match, Unit unit, HexCoord from, int percent, PositionReading reading, Func<Unit, bool> allow)
    {
        Blow best = default;
        foreach (Unit enemy in reading.Hostile ?? BattleRoster.VisibleEnemies(match, unit.OwnerId))
        {
            if (!allow(enemy) || !MovementRules.IsWithinRange(from, enemy.Position, unit.Stats.MinimumRange, unit.Stats.Range))
            {
                continue;
            }

            Blow blow = Measure(match, unit, enemy, from, percent, reading);
            if (blow.Score > best.Score)
            {
                best = blow;
            }
        }

        return best;
    }

    public static int ChargedPercent(Match match, Unit unit)
    {
        if (match.GetChargedActiveSkill(unit.Id) is not string skillId)
        {
            return 100;
        }

        foreach (Skill skill in unit.Skills)
        {
            if (skill.Id == skillId && skill.Kind == SkillKind.Active)
            {
                return skill.AttackPercent;
            }
        }

        return 100;
    }

    public static int Hit(Match match, CombatPreview attacker, CombatPreview defender, int percent)
    {
        var strike = new CombatProfile(
            CombatFormulas.Scale(attacker.Attack, percent),
            attacker.Block,
            attacker.Accuracy,
            attacker.Evasion,
            attacker.Critical);
        var wall = new CombatProfile(
            defender.Attack,
            defender.Block,
            defender.Accuracy,
            defender.Evasion,
            defender.Critical);
        int normal = CombatFormulas.Exchange(strike, wall, match.Rules.MinimumDamage, criticalRoll: 99).FinalDamage;
        int critical = CombatFormulas.Exchange(strike, wall, match.Rules.MinimumDamage, criticalRoll: 0).FinalDamage;
        int critChance = CombatFormulas.CriticalPercent(strike.Critical, wall.Critical);
        long mixed = (long)normal * (100 - critChance) + (long)critical * critChance;
        int onHit = (int)(mixed / 100);
        int hitChance = CombatFormulas.HitPercent(strike.Accuracy, wall.Evasion);
        if (hitChance >= 100)
        {
            return onHit;
        }

        return (int)((long)onHit * hitChance / 100);
    }

    private static Blow Measure(Match match, Unit unit, Unit enemy, HexCoord from, int percent, PositionReading reading)
    {
        CombatPreview attacker = match.PreviewCombat(unit.Id, from);
        CombatPreview defender = match.GetCombatPreview(enemy.Id);
        int dealt = Hit(match, attacker, defender, percent);
        bool kills = dealt >= enemy.Stats.Health;
        bool answers = !kills && CanAnswer(match, enemy, from, defender.Morale);
        int taken = answers ? Hit(match, defender, attacker, percent: 100) : 0;
        bool dies = taken >= unit.Stats.Health;
        bool priority = enemy.Id == reading.PriorityId;
        bool endsBattle = kills && reading.Enemies == 1;
        int score = Score(dealt, taken, kills, dies, priority, endsBattle);
        return new Blow(score, kills, endsBattle, enemy.Id);
    }

    private static int Score(int dealt, int taken, bool kills, bool dies, bool priority, bool endsBattle)
    {
        if (dealt <= 0)
        {
            return 0;
        }

        if (dies)
        {
            return kills && (priority || endsBattle) ? 6800 : 0;
        }

        int score = dealt * 25 - taken * 20;
        if (kills)
        {
            score += 4500;
        }

        if (priority)
        {
            score += 1200;
        }

        if (score > 0)
        {
            return score;
        }

        return kills || priority ? dealt : 0;
    }

    private static bool CanAnswer(Match match, Unit defender, HexCoord from, int morale)
    {
        if (!defender.IsAlive || MoraleRank.FromTotal(morale).IsStunned)
        {
            return false;
        }

        foreach (Skill skill in defender.Skills)
        {
            if (skill.PreventsCounterattack)
            {
                return false;
            }
        }

        return MovementRules.IsWithinRange(defender.Position, from, defender.Stats.MinimumRange, defender.Stats.Range);
    }
}
