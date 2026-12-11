using Strategy.Core.Actions;
using Strategy.Core.Buildings;
using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Skills;
using Strategy.Core.Stats;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Sessions;

// Attacks, counterattacks, supply strikes, and tower fire.
public sealed partial class Match
{
    /// <summary>
    /// One morale step for destroying an enemy supply or base.
    /// Two round endings remove it. A second building adds another step on its own clock.
    /// </summary>
    private static readonly EffectDefinition SupplyMorale = new(
        "supply-morale",
        "Supply",
        EffectType.Active,
        EffectTrigger.None,
        0,
        AmbushDuration,
        EffectScaling.None,
        ActivationTrigger.RoundEnd,
        stacking: StackingPolicy.Stack,
        moraleBonus: 1);

    /// <summary>
    /// Attack and block for a unit in this battle. The numbers are the effective stats
    /// <see cref="CombatResolver"/> uses when an attack is resolved.
    /// </summary>
    public CombatPreview GetCombatPreview(EntityId unitId)
    {
        StatBreakdown stats = GetStatBreakdown(unitId);
        CombatProfile profile = CombatFormulas.FromEffective(stats.Effective);
        return new CombatPreview(profile.Damage, profile.Defense)
        {
            Evasion = profile.Evasion,
            Accuracy = profile.Accuracy,
            Critical = profile.Critical,
            Morale = stats.MoraleScore,
            Rage = GetRage(unitId),
            RageCapacity = GetRageCapacity(unitId)
        };
    }

    /// <summary>
    /// Attack and block this unit would have on <paramref name="position"/>.
    /// The unit does not move. Terrain and the enemies around that hex are included, so a hill or a flank is visible before the step.
    /// An off-map hex uses no terrain modifier.
    /// </summary>
    public CombatPreview PreviewCombat(EntityId unitId, HexCoord position)
    {
        Unit unit = RequireUnit(unitId);
        if (unit.BattleStats is not StatSheet sheet)
        {
            throw new InvalidOperationException($"Unit {unitId} has no battle stats.");
        }

        TerrainModifier modifier = TerrainModifier.None;
        TerrainType terrain = TerrainType.Plain;
        if (Map.Contains(position))
        {
            HexTile tile = Map.GetTile(position);
            terrain = tile.Terrain;
            modifier = TerrainRuleResolver.Resolve(_terrain.Get(terrain), HasNaval(unit));
        }

        StatBreakdown stats = sheet.Evaluate(_effects, modifier, terrain, PositionMoraleSteps(unit, position));
        CombatProfile profile = CombatFormulas.FromEffective(stats.Effective);
        return new CombatPreview(profile.Damage, profile.Defense)
        {
            Evasion = profile.Evasion,
            Accuracy = profile.Accuracy,
            Critical = profile.Critical,
            Morale = stats.MoraleScore,
            Rage = GetRage(unitId),
            RageCapacity = GetRageCapacity(unitId)
        };
    }

    /// <summary>
    /// Resolves an attack with the terrain modifier of each unit's current hex.
    /// A stunned attacker is rejected. One usable attack charge is spent, then the attacker's normal activation completes.
    /// Completing it forfeits unused charges that cannot survive completion, including a normal move that was not taken.
    /// Charges marked to survive completion stay. A rejected attack changes neither health nor grants.
    /// An attack from ambush ends that hide and gives the defender one morale step for two rounds before the exchange.
    /// A defender hidden from the attacker is not a legal target.
    /// A unit on the attacker's side is not a legal target.
    /// A landed attack then lets the defender counterattack when the attacker is inside the defender's range.
    /// The defender does not counter when stunned, defeated, or when one of their skills forbids it.
    /// A counterattack spends no attack charge, does not finish the defender's activation, and can happen again on the next hit.
    /// A unit reduced to zero health leaves its hex and the battle.
    /// The strike that defeats a unit pays experience to the striking unit and to its general.
    /// A tower shot pays none.
    /// </summary>
    public bool TryAttack(EntityId attackerId, EntityId defenderId, out AttackResult result)
    {
        result = default;
        Unit? attacker = FindUnit(attackerId);
        Unit? defender = FindUnit(defenderId);
        if (attacker is null || defender is null || attacker.Id == defender.Id || SameSide(attacker.OwnerId, defender.OwnerId))
        {
            return false;
        }

        if (IsStunned(attacker) || IsRouting(attacker.Id))
        {
            return false;
        }

        if (!attacker.IsAlive || !defender.IsAlive || !HasUsable(attacker.Id, UnitActionKind.Attack))
        {
            return false;
        }

        if (!IsVisibleTo(defender.Id, attacker.OwnerId))
        {
            return false;
        }

        if (!CanRoute(attacker)
            || !Map.Contains(defender.Position)
            || Map.GetTile(defender.Position).Occupant != defender.Id
            || !IsWithinAttackRange(attacker.Id, defender.Position))
        {
            return false;
        }

        if (_ambushRounds.Remove(attacker.Id))
        {
            _effects.Apply(defender.Id, AmbushShock);
        }

        result = ResolveStrike(attacker, defender, ChargedAttackPercent(attacker));
        if (result.DefenderDefeated)
        {
            AwardDefeat(attacker, defender);
        }

        Consume(attacker.Id, UnitActionKind.Attack, 1);
        CompleteNormalActivation(attacker.Id);
        SpendChargedSkill(attacker);

        if (result.Damage.FinalDamage > 0)
        {
            ApplyTrigger(ActivationTrigger.DamageDealt, attacker.OwnerId, [attacker]);
            ApplyTrigger(ActivationTrigger.DamageReceived, defender.OwnerId, [defender]);
        }

        if (CanCounterattack(defender, attacker))
        {
            AttackResult counter = ResolveStrike(defender, attacker);
            if (counter.DefenderDefeated)
            {
                AwardDefeat(defender, attacker);
            }

            result = result with
            {
                Countered = true,
                CounterDamage = counter.Damage,
                AttackerDefeated = counter.DefenderDefeated
            };
            if (counter.Damage.FinalDamage > 0)
            {
                ApplyTrigger(ActivationTrigger.DamageDealt, defender.OwnerId, [defender]);
                ApplyTrigger(ActivationTrigger.DamageReceived, attacker.OwnerId, [attacker]);
            }
        }

        ReleaseDefeated();
        DropBrokenAmbush();
        return true;
    }

    /// <summary>
    /// Destroys an enemy building inside the attacker's range.
    /// The attack spends one attack charge and finishes the attacker's normal activation.
    /// Destroying a supply or a base gives every living unit on the attacker's side one morale step for two rounds.
    /// A tower or a wall does not. A second supply or base adds another step.
    /// A building on the attacker's side is left in place.
    /// An attack from ambush ends that hide. The building is not a unit, so nobody takes the ambush shock.
    /// A rejected attempt changes neither the building nor morale.
    /// Destroying the last base ends the battle.
    /// The attacker and its general earn experience from the owner's level.
    /// </summary>
    public bool TryDestroyBuilding(EntityId attackerId, EntityId buildingId)
    {
        Unit? attacker = FindUnit(attackerId);
        Building? building = FindBuilding(buildingId);
        if (attacker is null || building is null || SameSide(building.OwnerId, attacker.OwnerId))
        {
            return false;
        }

        if (!attacker.IsAlive || IsStunned(attacker) || IsRouting(attacker.Id) || !HasUsable(attacker.Id, UnitActionKind.Attack))
        {
            return false;
        }

        if (!CanRoute(attacker) || !IsWithinAttackRange(attacker.Id, building.Position))
        {
            return false;
        }

        bool grantsMorale = building.Kind is BuildingKind.Supply or BuildingKind.Base;
        AwardBuilding(attacker, GetLevel(building.OwnerId));
        _ambushRounds.Remove(attacker.Id);
        _buildings.Remove(building);
        if (building.Kind == BuildingKind.Base)
        {
            _baseByOwner.Remove(building.OwnerId);
        }

        if (grantsMorale)
        {
            foreach (Unit ally in _units)
            {
                if (ally.IsAlive && SameSide(ally.OwnerId, attacker.OwnerId))
                {
                    _effects.Apply(ally.Id, SupplyMorale);
                }
            }
        }

        Consume(attacker.Id, UnitActionKind.Attack, 1);
        CompleteNormalActivation(attacker.Id);
        SpendChargedSkill(attacker);
        Conclude();
        return true;
    }

    /// <summary>
    /// Resolves one strike from the current terrain and morale of both units.
    /// The strike spends no action charge and does not answer itself with another counterattack.
    /// </summary>
    private AttackResult ResolveStrike(Unit attacker, Unit defender, int damagePercent = 100)
    {
        UnitTerrainContext attackerContext = GetTerrainContext(attacker.Id);
        UnitTerrainContext defenderContext = GetTerrainContext(defender.Id);
        return _combat.ResolveAttack(
            attacker,
            defender,
            attackerContext.Modifier,
            defenderContext.Modifier,
            attackerContext.Definition.Terrain,
            defenderContext.Definition.Terrain,
            MoraleSteps(attacker),
            MoraleSteps(defender),
            damagePercent);
    }

    /// <summary>
    /// True when <paramref name="defender"/> can strike back at <paramref name="attacker"/>.
    /// Range uses the defender's attack range. Stun and a skill that forbids counterattacks both reject the reply.
    /// A missing attack charge does not reject it.
    /// </summary>
    private bool CanCounterattack(Unit defender, Unit attacker)
    {
        if (!defender.IsAlive || !attacker.IsAlive || IsStunned(defender) || PreventsCounterattack(defender))
        {
            return false;
        }

        if (!CanRoute(defender) || !CanRoute(attacker))
        {
            return false;
        }

        return IsWithinAttackRange(defender.Id, attacker.Position);
    }

    private static bool PreventsCounterattack(Unit unit)
    {
        foreach (Skill skill in unit.Skills)
        {
            if (skill.PreventsCounterattack)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Resolves an attack with the terrain modifier of each unit's current hex.
    /// The damage formula stays in <see cref="CombatResolver"/>.
    /// </summary>
    public AttackResult ResolveAttack(EntityId attackerId, EntityId defenderId)
    {
        if (!TryAttack(attackerId, defenderId, out AttackResult result))
        {
            throw new InvalidOperationException($"Unit {attackerId} cannot attack {defenderId}.");
        }

        return result;
    }

    /// <summary>
    /// True when <paramref name="target"/> is on the map and within the unit's attack band.
    /// The hex distance must be from the unit's minimum range through its maximum range.
    /// Terrain and units between the attacker and the target do not block the shot.
    /// </summary>
    public bool IsWithinAttackRange(EntityId unitId, HexCoord target)
    {
        Unit unit = RequireUnit(unitId);
        return Map.Contains(target)
            && MovementRules.IsWithinRange(unit.Position, target, unit.Stats.MinimumRange, unit.Stats.Range);
    }

    /// <summary>
    /// Each of this owner's towers strikes every living unit of the other side it can see within its level in hexes.
    /// Damage is the tower's level through the defense curve, and at least one when that level is above zero.
    /// The shot does not spend an action and the defender does not strike back.
    /// </summary>
    private void FireTowers(int owner)
    {
        var towers = new List<Building>();
        foreach (Building building in _buildings)
        {
            if (building.OwnerId == owner && building.Kind == BuildingKind.Tower)
            {
                towers.Add(building);
            }
        }

        foreach (Building tower in towers)
        {
            int level = GetBuildingLevel(tower);
            if (level <= 0)
            {
                continue;
            }

            var targets = new List<Unit>();
            foreach (Unit unit in _units)
            {
                if (unit.IsAlive
                    && !SameSide(unit.OwnerId, owner)
                    && IsVisibleTo(unit.Id, owner)
                    && unit.Position.DistanceTo(tower.Position) <= level)
                {
                    targets.Add(unit);
                }
            }

            foreach (Unit target in targets)
            {
                if (!target.IsAlive)
                {
                    continue;
                }

                int defense = GetStatBreakdown(target.Id).Effective.Defense;
                int dealt = CombatFormulas.Strike(level, defense);
                if (dealt == 0)
                {
                    dealt = 1;
                }

                target.ApplyDamage(dealt);
            }
        }
    }
}
