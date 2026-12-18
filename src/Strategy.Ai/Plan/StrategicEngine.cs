using Strategy.Ai.Expert;
using Strategy.Core.Buildings;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Stats;
using Strategy.Core.Units;

namespace Strategy.Ai.Plan;

/// <summary>The stance a side takes for this look at the battle.</summary>
public enum BattleDoctrine
{
    /// <summary>Close with the priority enemy. A nearer supply is still a raid.</summary>
    Assault,

    /// <summary>The visible enemy army is stronger and no blow is worth taking. Fall back to a friendly base.</summary>
    Defend,

    /// <summary>No enemy army is visible. Take the enemy buildings.</summary>
    Siege
}

/// <summary>
/// The stance chosen for one side, with the fighting power that choice compared.
/// Enemy power counts visible living enemies only.
/// </summary>
public readonly record struct BattleIntent(BattleDoctrine Doctrine, int OwnPower, int EnemyPower);

/// <summary>
/// Chooses the stance for one side before any unit is given a job.
/// Assault closes with the enemy army. Defend falls back to a friendly base when that army is stronger and no blow is worth taking.
/// Siege takes buildings when no enemy army is visible.
/// The same position always yields the same stance.
/// </summary>
public static class StrategicEngine
{
    /// <summary>Reads the stance for <paramref name="ownerId"/> from the units and buildings currently in the match.</summary>
    public static BattleIntent Read(Match match, int ownerId)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        return Choose(match, BattleSurvey.Take(match, ownerId));
    }

    /// <summary>Chooses the stance from a survey already taken for this decision.</summary>
    internal static BattleIntent Choose(Match match, BattleSurvey survey)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(survey);
        if (!survey.EnemySeen)
        {
            return new BattleIntent(BattleDoctrine.Siege, survey.OwnPower, survey.EnemyPower);
        }

        if (survey.EnemyPower > survey.OwnPower && HasOwnBase(match, survey.OwnerId) && !HasTrade(match, survey.Own, survey.Hostile))
        {
            return new BattleIntent(BattleDoctrine.Defend, survey.OwnPower, survey.EnemyPower);
        }

        return new BattleIntent(BattleDoctrine.Assault, survey.OwnPower, survey.EnemyPower);
    }

    private static bool HasOwnBase(Match match, int ownerId)
    {
        foreach (Building building in match.Buildings)
        {
            if (match.SameSide(building.OwnerId, ownerId) && building.Kind == BuildingKind.Base)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasTrade(Match match, List<Unit> own, IReadOnlyList<Unit> hostile)
    {
        foreach (Unit unit in own)
        {
            if (!match.HasAttackAction(unit.Id))
            {
                continue;
            }

            int percent = ExchangeJudge.ChargedPercent(match, unit);
            var reading = new PositionReading(null, null, false, percent, Enemies: 1, default, hostile);
            if (ExchangeJudge.BestBlow(match, unit, unit.Position, percent, reading, static _ => true).Score > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Level times current health, range, and combat stats. This is the match's fighting power for one unit.</summary>
    internal static int UnitPower(Match match, Unit unit)
    {
        StatVector stats = StatCalculator.CalculateBase(unit);
        int body = unit.Stats.Health;
        body = RuleLimits.SaturatingAdd(body, unit.Stats.Range);
        body = RuleLimits.SaturatingAdd(body, stats.Damage);
        body = RuleLimits.SaturatingAdd(body, stats.Defense);
        body = RuleLimits.SaturatingAdd(body, stats.Accuracy);
        body = RuleLimits.SaturatingAdd(body, stats.Evasion);
        body = RuleLimits.SaturatingAdd(body, stats.Movement);
        body = RuleLimits.SaturatingAdd(body, stats.Critical);
        body = RuleLimits.SaturatingAdd(body, stats.Mental);
        return RuleLimits.SaturatingMultiply(match.GetLevel(unit.OwnerId), body);
    }
}
