using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Stats;

namespace Strategy.Core.Combat;

/// <summary>
/// Combat stats for one unit during one exchange.
/// Terrain, morale, and effects are already in these numbers. The unit's stored stats are not.
/// Rage is the general's gauge and is not part of this profile.
/// </summary>
public readonly record struct CombatProfile(
    int Damage,
    int Defense,
    int Accuracy,
    int Evasion,
    int Critical);

/// <summary>
/// One attack after the combat curves. Incoming damage is the attacker's conditioned damage.
/// </summary>
public readonly record struct CombatExchange(int IncomingDamage, int FinalDamage)
{
    /// <summary>Damage removed by defense. An evaded attack delivers nothing, so this is the whole incoming swing.</summary>
    public int BlockedDamage => Math.Max(0, IncomingDamage - FinalDamage);

    /// <summary>True when evasion avoided the attack. No damage and no critical follow.</summary>
    public bool Evaded { get; init; }

    /// <summary>True when the critical roll added damage.</summary>
    public bool Critical { get; init; }
}

/// <summary>
/// Non-linear combat curves. Terrain bonuses apply only here, and only for the unit in the fight.
/// A bonus contributes less as that unit's own stat grows. Nothing here writes back onto the unit.
/// </summary>
public static class CombatFormulas
{
    /// <summary>Scale used by every curve. A stat at this value halves a terrain bonus.</summary>
    public const int Anchor = 100;

    /// <summary>Lowest chance, in percent, that an attack with an evasion contest can land.</summary>
    public const int MinimumHitPercent = 5;

    /// <summary>Highest chance, in percent, that an attack with an evasion contest can land.</summary>
    public const int MaximumHitPercent = 95;

    /// <summary>A landed critical deals at least this percent of the defense result.</summary>
    public const int MinimumCriticalDamagePercent = 120;

    /// <summary>
    /// Extra percent a critical can add above <see cref="MinimumCriticalDamagePercent"/>.
    /// The attacker's share of the critical contest fills this range, so the hit tops out at 170 percent.
    /// </summary>
    public const int CriticalDamageSpread = 50;

    /// <summary>
    /// Scales <paramref name="value"/> by <paramref name="percent"/>. 100 leaves the value unchanged.
    /// The result rounds to the nearest integer, and a tie rounds away from zero.
    /// </summary>
    public static int Scale(int value, int percent)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Scaled value cannot be negative.");
        }

        if (percent < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(percent), percent, "Percent cannot be negative.");
        }

        if (percent == 100 || value == 0)
        {
            return value;
        }

        long numerator = (long)value * percent;
        numerator += 50;
        long scaled = numerator / 100;
        return scaled >= int.MaxValue ? int.MaxValue : (int)scaled;
    }

    /// <summary>
    /// Applies one terrain bonus to one unit stat for this fight.
    /// Contribution is <c>bonus * Anchor / (stat + Anchor)</c>, rounded to the nearest integer.
    /// A zero bonus leaves the stat unchanged. The result is never negative.
    /// </summary>
    public static int Condition(int stat, int terrainBonus)
    {
        if (stat < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stat), stat, "Combat stat cannot be negative.");
        }

        if (terrainBonus == 0)
        {
            return stat;
        }

        long denominator = (long)stat + Anchor;
        long numerator = (long)terrainBonus * Anchor;
        long half = denominator / 2;
        numerator += numerator >= 0 ? half : -half;
        long contribution = numerator / denominator;
        long conditioned = (long)stat + contribution;
        if (conditioned >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return conditioned <= 0 ? 0 : (int)conditioned;
    }

    /// <summary>
    /// Profile from effective stats. Terrain, morale, and effects are already in those numbers.
    /// Mental is not copied here. It fills the rage gauge instead.
    /// </summary>
    public static CombatProfile FromEffective(StatVector stats)
    {
        return new CombatProfile(
            stats.Damage,
            stats.Defense,
            stats.Accuracy,
            stats.Evasion,
            stats.Critical);
    }

    /// <summary>
    /// Builds the stats used for this fight. Equipment and mitigation belong in the stat arguments.
    /// Terrain morale is not applied here. The battle stat calculator uses <see cref="Condition"/>
    /// and exposes the result through <see cref="FromEffective"/>.
    /// </summary>
    public static CombatProfile Profile(
        int damage,
        int defense,
        int accuracy,
        int evasion,
        int critical,
        TerrainModifier terrain)
    {
        return new CombatProfile(
            Condition(damage, RuleLimits.SaturatingAdd(terrain.OutgoingDamage, terrain.Damage)),
            Condition(defense, RuleLimits.SaturatingAdd(terrain.Armor, terrain.Defense)),
            Condition(accuracy, terrain.Accuracy),
            Condition(evasion, terrain.Evasion),
            Condition(critical, terrain.Critical));
    }

    /// <summary>
    /// Rage from mental. Zero mental has zero rage.
    /// The curve is <c>mental * mental / (mental + Anchor)</c>.
    /// Battle fill passes effective mental, so a morale shift on mental is already included.
    /// This amount is how far rage fills on one owner turn. A higher mental fills faster.
    /// </summary>
    public static int Rage(int mental)
    {
        if (mental < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(mental), mental, "Mental cannot be negative.");
        }

        if (mental == 0)
        {
            return 0;
        }

        return (int)((long)mental * mental / ((long)mental + Anchor));
    }

    /// <summary>
    /// Rage gained on one fill. Zero mental gains nothing.
    /// Any other mental gains at least one, even when the curve rounds to zero.
    /// </summary>
    public static int RageFill(int mental)
    {
        int gain = Rage(mental);
        if (mental > 0 && gain == 0)
        {
            return 1;
        }

        return gain;
    }

    /// <summary>
    /// Damage after defense. Defense at or above damage prevents the attack.
    /// Otherwise the result is <c>damage * damage / (damage + defense)</c>.
    /// </summary>
    public static int Strike(int damage, int defense)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), damage, "Damage cannot be negative.");
        }

        if (defense < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defense), defense, "Defense cannot be negative.");
        }

        if (damage == 0 || defense >= damage)
        {
            return 0;
        }

        if (defense == 0)
        {
            return damage;
        }

        return (int)((long)damage * damage / ((long)damage + defense));
    }

    /// <summary>
    /// Chance, in percent, that the attack lands. Evasion is not part of the damage.
    /// Each side brings the same curve as damage. Accuracy is weighted 3 and evasion 2, so a dodge is a little less common.
    /// The contest is <c>3 × accuracy² / (3 × accuracy² + 2 × evasion²)</c>, then held from
    /// <see cref="MinimumHitPercent"/> through <see cref="MaximumHitPercent"/>.
    /// Zero evasion is a sure hit. When both are zero, the attack lands.
    /// </summary>
    public static int HitPercent(int accuracy, int evasion)
    {
        if (accuracy < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(accuracy), accuracy, "Accuracy cannot be negative.");
        }

        if (evasion < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(evasion), evasion, "Evasion cannot be negative.");
        }

        if (evasion == 0)
        {
            return 100;
        }

        long accuracyScore = (long)accuracy * accuracy * 3;
        long evasionScore = (long)evasion * evasion * 2;
        int percent = (int)(accuracyScore * 100 / (accuracyScore + evasionScore));
        if (percent < MinimumHitPercent)
        {
            return MinimumHitPercent;
        }

        if (percent > MaximumHitPercent)
        {
            return MaximumHitPercent;
        }

        return percent;
    }

    /// <summary>
    /// True when this roll lands the attack.
    /// <paramref name="roll"/> is from 0 through 99 when evasion is above zero, and the attack lands when the roll is below <see cref="HitPercent"/>.
    /// </summary>
    public static bool Lands(int accuracy, int evasion, int roll)
    {
        int percent = HitPercent(accuracy, evasion);
        if (percent >= 100)
        {
            return true;
        }

        if (roll < 0 || roll >= 100)
        {
            throw new ArgumentOutOfRangeException(nameof(roll), roll, "Hit roll must be from 0 through 99.");
        }

        return roll < percent;
    }

    /// <summary>
    /// True when this roll crits a landed attack.
    /// <paramref name="roll"/> is from 0 through 99, and the critical lands when the roll is below <see cref="CriticalPercent"/>.
    /// </summary>
    public static bool Crits(int attackerCritical, int defenderCritical, int roll)
    {
        int percent = CriticalPercent(attackerCritical, defenderCritical);
        if (percent <= 0)
        {
            return false;
        }

        if (roll < 0 || roll >= 100)
        {
            throw new ArgumentOutOfRangeException(nameof(roll), roll, "Critical roll must be from 0 through 99.");
        }

        return roll < percent;
    }

    /// <summary>
    /// Chance, in percent, that a landed attack crits.
    /// The attacker's critical is weighted 2 and the defender's 3, so a critical is a little less common.
    /// The contest is <c>2 × attacker² / (2 × attacker² + 3 × defender²)</c>, then held from
    /// <see cref="MinimumHitPercent"/> through <see cref="MaximumHitPercent"/>.
    /// Zero attacker critical never crits. Zero defender critical is the high cap.
    /// </summary>
    public static int CriticalPercent(int attackerCritical, int defenderCritical)
    {
        if (attackerCritical < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attackerCritical), attackerCritical, "Critical cannot be negative.");
        }

        if (defenderCritical < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defenderCritical), defenderCritical, "Critical cannot be negative.");
        }

        if (attackerCritical == 0)
        {
            return 0;
        }

        if (defenderCritical == 0)
        {
            return MaximumHitPercent;
        }

        long attackerScore = (long)attackerCritical * attackerCritical * 2;
        long defenderScore = (long)defenderCritical * defenderCritical * 3;
        int percent = (int)(attackerScore * 100 / (attackerScore + defenderScore));
        if (percent < MinimumHitPercent)
        {
            return MinimumHitPercent;
        }

        if (percent > MaximumHitPercent)
        {
            return MaximumHitPercent;
        }

        return percent;
    }

    /// <summary>
    /// Extra damage added when a critical lands. It is not added on a normal hit.
    /// The hit becomes <see cref="MinimumCriticalDamagePercent"/> of the defense result, plus the critical contest
    /// scaled onto <see cref="CriticalDamageSpread"/>, so the total runs from 120% through 170%.
    /// The contest is <c>attacker² / (attacker² + defender²)</c>. Equal critical adds 25, for 145% of the hit.
    /// A defender with no critical is the 170% cap. An attacker with no critical adds nothing.
    /// </summary>
    public static int CriticalBonus(int damage, int attackerCritical, int defenderCritical)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), damage, "Damage cannot be negative.");
        }

        if (attackerCritical < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attackerCritical), attackerCritical, "Critical cannot be negative.");
        }

        if (defenderCritical < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defenderCritical), defenderCritical, "Critical cannot be negative.");
        }

        if (damage == 0 || attackerCritical == 0)
        {
            return 0;
        }

        int percent = CriticalDamagePercent(attackerCritical, defenderCritical);
        long total = (long)damage * percent / 100;
        if (total <= damage)
        {
            return 0;
        }

        return total >= int.MaxValue ? int.MaxValue - damage : (int)total - damage;
    }

    /// <summary>
    /// Percent of the defense result a critical deals. It runs from <see cref="MinimumCriticalDamagePercent"/> through 170.
    /// Zero attacker critical returns 100, because that attack never crits and the hit stays the defense result.
    /// </summary>
    public static int CriticalDamagePercent(int attackerCritical, int defenderCritical)
    {
        if (attackerCritical < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attackerCritical), attackerCritical, "Critical cannot be negative.");
        }

        if (defenderCritical < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(defenderCritical), defenderCritical, "Critical cannot be negative.");
        }

        if (attackerCritical == 0)
        {
            return 100;
        }

        return MinimumCriticalDamagePercent + CriticalSpread(attackerCritical, defenderCritical);
    }

    /// <summary>
    /// Points, from 0 through <see cref="CriticalDamageSpread"/>, that the critical contest adds to the damage percent.
    /// </summary>
    private static int CriticalSpread(int attackerCritical, int defenderCritical)
    {
        if (defenderCritical == 0)
        {
            return CriticalDamageSpread;
        }

        long attackerScore = (long)attackerCritical * attackerCritical;
        long defenderScore = (long)defenderCritical * defenderCritical;
        return (int)((long)CriticalDamageSpread * attackerScore / (attackerScore + defenderScore));
    }

    /// <summary>
    /// Resolves one attack.
    /// The hit roll is checked first. A miss delivers nothing.
    /// <paramref name="roll"/> is from 0 through 99 when evasion is above zero.
    /// A landed attack is defense, then a critical roll. The roll is from 0 through 99.
    /// A critical adds damage from the attacker's critical against the defender's critical.
    /// Defense that removes the hit still places one damage when the attacker has damage.
    /// A higher minimum can raise a partial hit, and that raise stops at the attacker's damage.
    /// </summary>
    public static CombatExchange Exchange(
        CombatProfile attacker,
        CombatProfile defender,
        int minimumDamage,
        int roll = 0,
        int criticalRoll = 0)
    {
        if (minimumDamage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumDamage), minimumDamage, "Minimum damage cannot be negative.");
        }

        if (!Lands(attacker.Accuracy, defender.Evasion, roll))
        {
            return new CombatExchange(attacker.Damage, 0) { Evaded = true };
        }

        int traded = Strike(attacker.Damage, defender.Defense);
        int bonus = Crits(attacker.Critical, defender.Critical, criticalRoll)
            ? CriticalBonus(traded, attacker.Critical, defender.Critical)
            : 0;
        int dealt = bonus > int.MaxValue - traded ? int.MaxValue : traded + bonus;
        if (dealt > 0 && dealt < minimumDamage)
        {
            dealt = Math.Min(minimumDamage, attacker.Damage);
        }

        if (dealt == 0 && attacker.Damage > 0)
        {
            dealt = 1;
        }

        return new CombatExchange(attacker.Damage, dealt) { Critical = bonus > 0 };
    }
}
