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

// Buildings, ownership, the lead, and the rout.
public sealed partial class Match
{
    /// <summary>
    /// One morale step on every other player's units when a side finishes its retreat and leaves the map.
    /// Two round endings remove it. A second retreat adds another step.
    /// </summary>
    /// <summary>
    /// One morale step on every remaining unit when the lead falls.
    /// It lasts the battle's turn cap, one round at a time.
    /// </summary>
    private static readonly EffectDefinition LeadLoss = new(
        "lead-fallen",
        "Lead fallen",
        EffectType.Active,
        EffectTrigger.None,
        0,
        GameRules.TurnCap,
        EffectScaling.None,
        ActivationTrigger.RoundEnd,
        stacking: StackingPolicy.Ignore,
        moraleBonus: -1);

    /// <summary>
    /// One morale step on every other player's units when a side finishes its retreat and leaves the map.
    /// Two round endings remove it. A second retreat adds another step.
    /// </summary>
    private static readonly EffectDefinition RetreatShock = new(
        "retreat-shock",
        "Retreat",
        EffectType.Active,
        EffectTrigger.None,
        0,
        AmbushDuration,
        EffectScaling.None,
        ActivationTrigger.RoundEnd,
        stacking: StackingPolicy.Stack,
        moraleBonus: -1);

    /// <summary>True when this unit was the first one placed for its owner.</summary>
    public bool IsLead(EntityId unitId)
    {
        Unit unit = RequireUnit(unitId);
        return _leadByOwner.TryGetValue(unit.OwnerId, out EntityId leadId) && leadId == unitId;
    }

    /// <summary>True after this unit's lead has fallen. The player cannot order it.</summary>
    public bool IsRouting(EntityId unitId)
    {
        Unit unit = RequireUnit(unitId);
        return _routing.Contains(unit.OwnerId);
    }

    /// <summary>The first unit placed for an owner is that side's lead. The base is a separate building.</summary>
    private void AppointLead(Unit unit)
    {
        if (_leadByOwner.ContainsKey(unit.OwnerId))
        {
            return;
        }

        _leadByOwner[unit.OwnerId] = unit.Id;
    }

    /// <summary>Drops a lead appointment when placement is rolled back.</summary>
    private void ForgetLead(Unit unit)
    {
        if (_leadByOwner.TryGetValue(unit.OwnerId, out EntityId leadId) && leadId == unit.Id)
        {
            _leadByOwner.Remove(unit.OwnerId);
        }
    }

    /// <summary>
    /// Places a building on an empty passable hex. A side has one base, and that hex is where its units retreat.
    /// A rejected placement leaves the map unchanged.
    /// </summary>
    public bool TryPlaceBuilding(Building building, HexCoord position)
    {
        ArgumentNullException.ThrowIfNull(building);
        if (!Map.Contains(position) || FindBuilding(building.Id) is not null || (uint)building.OwnerId >= (uint)Sides.PlayerCount)
        {
            return false;
        }

        if (building.Kind == BuildingKind.Base && _baseByOwner.ContainsKey(building.OwnerId))
        {
            return false;
        }

        HexTile tile = Map.GetTile(position);
        if (tile.Occupant is not null
            || FindBuildingAt(position) is not null
            || !TerrainMovementRules.CanOccupy(tile, _terrain.Get(tile.Terrain)))
        {
            return false;
        }

        building.Position = position;
        _buildings.Add(building);
        if (building.Kind == BuildingKind.Base)
        {
            _baseWasPlaced = true;
            _baseByOwner[building.OwnerId] = position;
        }

        return true;
    }

    /// <summary>The building with this identity, or null when it is not in the battle.</summary>
    public Building? FindBuilding(EntityId buildingId)
    {
        foreach (Building building in _buildings)
        {
            if (building.Id == buildingId)
            {
                return building;
            }
        }

        return null;
    }

    /// <summary>Level of a player. A new player is level 1. Every building of that player uses this level.</summary>
    public int GetLevel(int ownerId)
    {
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        return _levelByOwner.TryGetValue(ownerId, out int level) ? level : 1;
    }

    /// <summary>Sets a player's level. The level must be at least 1. Every building of that player uses the new level.</summary>
    public void SetLevel(int ownerId, int level)
    {
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (level < 1 || level > RuleLimits.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be from 1 through {RuleLimits.MaxLevel}.");
        }

        _levelByOwner[ownerId] = level;
    }

    /// <summary>Level of a building. It is the owner's level.</summary>
    public int GetBuildingLevel(Building building)
    {
        ArgumentNullException.ThrowIfNull(building);
        return GetLevel(building.OwnerId);
    }

    /// <summary>The building holding a hex, or null when the hex is empty of buildings.</summary>
    public Building? FindBuildingAt(HexCoord position)
    {
        foreach (Building building in _buildings)
        {
            if (building.Position == position)
            {
                return building;
            }
        }

        return null;
    }

    /// <summary>
    /// The lead has fallen. Every remaining unit of that owner loses one morale step for 999 rounds
    /// and retreats toward the base, out of the player's control.
    /// </summary>
    private void BeginRout(int owner)
    {
        if (!_routing.Add(owner))
        {
            return;
        }

        foreach (Unit unit in _units)
        {
            if (unit.OwnerId == owner && unit.IsAlive)
            {
                _effects.Apply(unit.Id, LeadLoss);
            }
        }
        if (SideIsActive(owner))
        {
            MarchHome(owner);
        }
    }

    /// <summary>
    /// Walks every routing unit of <paramref name="owner"/> as close to the base as this turn's movement allows.
    /// A building holds its hex, so the unit stops beside the base. When every remaining unit is that close, they leave the battle.
    /// </summary>
    private void MarchHome(int owner)
    {
        if (!_routing.Contains(owner) || !_baseByOwner.TryGetValue(owner, out HexCoord home))
        {
            return;
        }

        var units = new List<Unit>();
        foreach (Unit unit in _units)
        {
            if (unit.OwnerId == owner && unit.IsAlive)
            {
                units.Add(unit);
            }
        }

        foreach (Unit unit in units)
        {
            if (unit.Position.DistanceTo(home) <= 1)
            {
                continue;
            }

            HexCoord destination = unit.Position;
            int nearest = unit.Position.DistanceTo(home);
            foreach (HexCoord hex in GetReachableTiles(unit.Id))
            {
                int distance = hex.DistanceTo(home);
                if (distance < nearest)
                {
                    nearest = distance;
                    destination = hex;
                }
            }

            if (destination != unit.Position)
            {
                MoveUnit(unit.Id, destination, commanded: false);
            }
        }

        if (GatheredAtBase(owner, home))
        {
            Withdraw(owner);
        }
    }

    /// <summary>True when this owner still has a unit and every one of them is next to the base.</summary>
    private bool GatheredAtBase(int owner, HexCoord home)
    {
        bool any = false;
        foreach (Unit unit in _units)
        {
            if (unit.OwnerId != owner || !unit.IsAlive)
            {
                continue;
            }

            any = true;
            if (unit.Position.DistanceTo(home) > 1)
            {
                return false;
            }
        }

        return any;
    }

    /// <summary>
    /// Removes a player who has finished retreating. The other players on that side stay.
    /// Every living unit of every other player, including allies, then loses one morale step for two rounds.
    /// </summary>
    private void Withdraw(int owner)
    {
        for (int index = _units.Count - 1; index >= 0; index--)
        {
            Unit unit = _units[index];
            if (unit.OwnerId != owner)
            {
                continue;
            }

            if (Map.Contains(unit.Position) && Map.GetTile(unit.Position).Occupant == unit.Id)
            {
                Map.GetTile(unit.Position).Occupant = null;
            }

            _units.RemoveAt(index);
            _movementSpent.Remove(unit.Id);
            _resource.Remove(unit.Id);
            _rage.Remove(unit.Id);
            _chargedActiveSkills.Remove(unit.Id);
            _ambushRounds.Remove(unit.Id);
            RemoveGrants(unit.Id);
            ClearCooldowns(unit.Id);
        }

        foreach (Unit unit in _units)
        {
            if (unit.IsAlive && unit.OwnerId != owner)
            {
                _effects.Apply(unit.Id, RetreatShock);
            }
        }

        Conclude();
    }
}
