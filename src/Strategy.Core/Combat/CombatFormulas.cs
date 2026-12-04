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
    /// <summary>Damage removed by defense and evasion. Critical damage can leave this at zero.</summary>
    public int BlockedDamage => Math.Max(0, IncomingDamage - FinalDamage);
}

/// <summary>
/// Non-linear combat curves. Terrain bonuses apply only here, and only for the unit in the fight.
/// A bonus contributes less as that unit's own stat grows. Nothing here writes back onto the unit.
/// </summary>
public static class CombatFormulas
{
    /// <summary>Scale used by every curve. A stat at this value halves a terrain bonus.</summary>
    public const int Anchor = 100;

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
    /// Damage after evasion. When accuracy and evasion are both zero, damage passes through.
    /// Accuracy of zero against any evasion connects nothing.
    /// Otherwise the result is <c>damage * accuracy / (accuracy + evasion)</c>.
    /// </summary>
    public static int Connect(int damage, int accuracy, int evasion)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), damage, "Damage cannot be negative.");
        }

        if (accuracy < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(accuracy), accuracy, "Accuracy cannot be negative.");
        }

        if (evasion < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(evasion), evasion, "Evasion cannot be negative.");
        }

        if (damage == 0 || (accuracy == 0 && evasion > 0))
        {
            return 0;
        }

        if (accuracy == 0 || evasion == 0)
        {
            return damage;
        }

        return (int)((long)damage * accuracy / ((long)accuracy + evasion));
    }

    /// <summary>
    /// Extra damage from critical. Zero critical adds nothing.
    /// The bonus is <c>damage * critical / (critical + Anchor)</c>.
    /// </summary>
    public static int CriticalBonus(int damage, int critical)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), damage, "Damage cannot be negative.");
        }

        if (critical < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(critical), critical, "Critical cannot be negative.");
        }

        if (damage == 0 || critical == 0)
        {
            return 0;
        }

        return (int)((long)damage * critical / ((long)critical + Anchor));
    }

    /// <summary>
    /// Resolves one attack.
    /// An attacker with damage places at least one damage, including when defense or evasion would remove the hit.
    /// A higher minimum can raise a partial hit, and no result exceeds the attacker's damage.
    /// </summary>
    public static CombatExchange Exchange(CombatProfile attacker, CombatProfile defender, int minimumDamage)
    {
        if (minimumDamage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumDamage), minimumDamage, "Minimum damage cannot be negative.");
        }

        int traded = Strike(attacker.Damage, defender.Defense);
        int connected = Connect(traded, attacker.Accuracy, defender.Evasion);
        int bonus = CriticalBonus(connected, attacker.Critical);
        int dealt = bonus > int.MaxValue - connected ? int.MaxValue : connected + bonus;
        if (dealt > 0 && dealt < minimumDamage)
        {
            dealt = Math.Min(minimumDamage, attacker.Damage);
        }

        if (dealt == 0 && attacker.Damage > 0)
        {
            dealt = 1;
        }

        return new CombatExchange(attacker.Damage, dealt);
    }
}
