using Strategy.Core.Effects;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Stats;
using Strategy.Core.Units;

namespace Strategy.Core.Combat;

/// <summary>
/// Resolves one attack from attacker stats, defender stats, equipment, and mitigation effects.
/// A hit is a roll of accuracy against evasion. No frame time is involved.
/// </summary>
public sealed class CombatResolver
{
    private readonly EffectSystem _effects;
    private readonly GameRules _rules;
    private readonly Random _random = new();

    /// <summary>Creates a resolver. Minimum damage on the rules cannot be negative.</summary>
    public CombatResolver(EffectSystem effects, GameRules rules)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(rules);
        if (rules.MinimumDamage < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rules),
                rules.MinimumDamage,
                "Minimum damage cannot be negative.");
        }

        _effects = effects;
        _rules = rules;
    }

    /// <summary>
    /// Resolves one attack from each unit's effective stats.
    /// Terrain is already inside those stats. This method does not change stored attributes.
    /// An evaded attack delivers nothing. A landed attack with damage places at least one.
    /// A minimum-damage rule can raise a partial hit, and that raise stops at the attacker's effective damage.
    /// </summary>
    public AttackResult ResolveAttack(
        Unit attacker,
        Unit defender,
        TerrainModifier attackerTerrain = default,
        TerrainModifier defenderTerrain = default,
        TerrainType? attackerTerrainType = null,
        TerrainType? defenderTerrainType = null,
        int attackerPositionMorale = 0,
        int defenderPositionMorale = 0,
        int damagePercent = 100)
    {
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(defender);
        if (damagePercent < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damagePercent), damagePercent, "Damage percent cannot be negative.");
        }

        CombatProfile attack = GetCombatProfile(attacker, attackerTerrain, attackerTerrainType, attackerPositionMorale);
        if (damagePercent != 100)
        {
            attack = attack with { Damage = CombatFormulas.Scale(attack.Damage, damagePercent) };
        }

        CombatProfile defense = GetCombatProfile(defender, defenderTerrain, defenderTerrainType, defenderPositionMorale);
        CombatExchange exchange = CombatFormulas.Exchange(
            attack,
            defense,
            _rules.MinimumDamage,
            HitRoll(defense.Evasion),
            CritRoll(attack.Critical));
        bool wasAlive = defender.IsAlive;
        defender.ApplyDamage(exchange.FinalDamage);
        var damage = new DamageResult(exchange.IncomingDamage, exchange.BlockedDamage, exchange.FinalDamage)
        {
            Evaded = exchange.Evaded,
            Critical = exchange.Critical
        };
        return new AttackResult(damage, wasAlive && !defender.IsAlive);
    }

    /// <summary>
    /// Effective combat stats for this fight. The stat calculator owns passive, terrain, morale, and effect modifiers.
    /// </summary>
    public CombatProfile GetCombatProfile(
        Unit unit,
        TerrainModifier terrain = default,
        TerrainType? occupied = null,
        int positionMorale = 0)
    {
        ArgumentNullException.ThrowIfNull(unit);
        StatBreakdown stats = unit.BattleStats is StatSheet battle
            ? battle.Evaluate(_effects, terrain, occupied, positionMorale)
            : StatCalculator.Evaluate(unit, _effects, terrain, occupied, frozenBase: null, frozenMaximumHp: null, positionMorale);
        return CombatFormulas.FromEffective(stats.Effective);
    }

    /// <summary>Effective damage for this fight.</summary>
    public int GetAttackPower(Unit unit, TerrainModifier terrain = default)
    {
        return GetCombatProfile(unit, terrain).Damage;
    }

    /// <summary>Effective defense for this fight.</summary>
    public int GetBlockAmount(Unit unit, TerrainModifier terrain = default)
    {
        return GetCombatProfile(unit, terrain).Defense;
    }

    /// <summary>One roll from 0 through 99. Zero evasion needs no roll, because that attack always lands.</summary>
    private int HitRoll(int evasion)
    {
        if (evasion <= 0)
        {
            return 0;
        }

        return _random.Next(100);
    }

    /// <summary>One roll from 0 through 99. Zero attacker critical needs no roll, because that attack never crits.</summary>
    private int CritRoll(int attackerCritical)
    {
        if (attackerCritical <= 0)
        {
            return 0;
        }

        return _random.Next(100);
    }
}
