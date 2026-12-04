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

// Ambush, visibility, and hidden stops.
public sealed partial class Match
{
    /// <summary>Rounds a new ambush lasts, including the round it starts.</summary>
    private const int AmbushDuration = 2;

    /// <summary>
    /// One morale step on the unit struck by an attack that breaks ambush.
    /// A second application while this step remains is discarded. Two round endings remove it.
    /// </summary>
    private static readonly EffectDefinition AmbushShock = new(
        "ambush-shock",
        "Ambush",
        EffectType.Active,
        EffectTrigger.None,
        0,
        AmbushDuration,
        EffectScaling.None,
        ActivationTrigger.RoundEnd,
        stacking: StackingPolicy.Ignore,
        moraleBonus: -1);

    /// <summary>True when this unit is hidden in ambush.</summary>
    public bool IsAmbushing(EntityId unitId)
    {
        return _ambushRounds.ContainsKey(unitId);
    }

    /// <summary>Rounds of ambush remaining, including the current one. Zero when the unit is not hidden.</summary>
    public int GetAmbushRounds(EntityId unitId)
    {
        return _ambushRounds.TryGetValue(unitId, out int rounds) ? rounds : 0;
    }

    /// <summary>
    /// True when <paramref name="viewerOwnerId"/> can see this unit.
    /// A hidden unit is visible to its side. Every other unit is visible.
    /// </summary>
    public bool IsVisibleTo(EntityId unitId, int viewerOwnerId)
    {
        Unit? unit = FindUnit(unitId);
        if (unit is null)
        {
            return false;
        }

        return !_ambushRounds.ContainsKey(unit.Id) || SameSide(unit.OwnerId, viewerOwnerId);
    }

    /// <summary>
    /// Hides the unit for two rounds. The unit must be alive, able to act, and standing on a forest.
    /// A unit already hidden is rejected, so a second entry does not extend the timer.
    /// Entering finishes the unit's normal activation.
    /// The hide ends when this unit attacks, when an enemy's destination is this hex, or when the two rounds run out.
    /// Moving and using a skill leave the hide in place.
    /// </summary>
    public bool TryEnterAmbush(EntityId unitId)
    {
        Unit? unit = FindUnit(unitId);
        if (unit is null || !unit.IsAlive || IsStunned(unit) || IsRouting(unit.Id) || _ambushRounds.ContainsKey(unit.Id))
        {
            return false;
        }

        if (!CanRoute(unit) || Map.GetTile(unit.Position).Terrain != TerrainType.Forest || _normalActivationComplete.Contains(unit.Id))
        {
            return false;
        }

        _ambushRounds[unit.Id] = AmbushDuration;
        CompleteNormalActivation(unit.Id);
        return true;
    }

    /// <summary>Spends one ambush round. The posture ends at zero.</summary>
    private void ExpireAmbush()
    {
        foreach (EntityId id in _ambushRounds.Keys.ToArray())
        {
            int remaining = _ambushRounds[id] - 1;
            if (remaining <= 0)
            {
                _ambushRounds.Remove(id);
            }
            else
            {
                _ambushRounds[id] = remaining;
            }
        }
    }

    /// <summary>Drops ambush bookkeeping for a unit that has left the battle. A living unit keeps the hide.</summary>
    private void DropBrokenAmbush()
    {
        foreach (EntityId id in _ambushRounds.Keys.ToArray())
        {
            Unit? unit = FindUnit(id);
            if (unit is null || !unit.IsAlive)
            {
                _ambushRounds.Remove(id);
            }
        }
    }

    /// <summary>True when a hidden enemy is standing on <paramref name="hex"/>.</summary>
    private bool IsHiddenStop(Unit mover, HexCoord hex)
    {
        EntityId? occupant = Map.GetTile(hex).Occupant;
        return occupant is EntityId occupiedBy && StandsHiddenFrom(occupiedBy, mover);
    }

    /// <summary>True when <paramref name="occupantId"/> is a living hidden enemy of <paramref name="mover"/>.</summary>
    private bool StandsHiddenFrom(EntityId occupantId, Unit mover)
    {
        return FindUnit(occupantId) is Unit occupant
            && occupant.IsAlive
            && !IsVisibleTo(occupant.Id, mover.OwnerId);
    }
}
