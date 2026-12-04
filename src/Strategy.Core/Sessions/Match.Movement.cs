using Strategy.Core.Actions;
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

// Placement, pathing, and movement.
public sealed partial class Match
{
    /// <summary>
    /// Places a unit on an empty in-bounds tile and attaches its starting effects.
    /// Attaching an effect does not tick it. A rejected placement changes neither the map nor the unit.
    /// </summary>
    public bool TryPlaceUnit(Unit unit, HexCoord position, IReadOnlyList<EffectDefinition>? startingEffects = null)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (startingEffects is not null)
        {
            foreach (EffectDefinition effect in startingEffects)
            {
                ArgumentNullException.ThrowIfNull(effect);
            }
        }

        if (FindUnit(unit.Id) is not null || !Map.Contains(position) || (uint)unit.OwnerId >= (uint)Sides.PlayerCount)
        {
            return false;
        }

        HexTile tile = Map.GetTile(position);
        if (tile.Occupant is not null || FindBuildingAt(position) is not null || !TerrainMovementRules.CanOccupy(tile, _terrain.Get(tile.Terrain)))
        {
            return false;
        }

        HexCoord previousPosition = unit.Position;
        unit.Position = position;
        tile.Occupant = unit.Id;
        _units.Add(unit);
        GrantNormalAllowance(unit);

        try
        {
            if (startingEffects is not null)
            {
                foreach (EffectDefinition effect in startingEffects)
                {
                    _effects.Apply(unit.Id, effect);
                }
            }

            foreach (EffectDefinition effect in PassiveEffects(unit))
            {
                _effects.Apply(unit.Id, effect);
            }

            StatSheet.Initialize(unit, _effects, tile.Terrain);
            FillRage(unit);
            AppointLead(unit);
            _deployedSides.Add(Sides.SideOf(unit.OwnerId));
            RememberFielded(unit);
            return true;
        }
        catch
        {
            if (startingEffects is not null)
            {
                foreach (EffectDefinition effect in startingEffects)
                {
                    _effects.Remove(unit.Id, effect.Id);
                }
            }

            foreach (EffectDefinition effect in PassiveEffects(unit))
            {
                _effects.Remove(unit.Id, effect.Id);
            }

            unit.ClearBattleStats();
            unit.Stats.RevertBattleHealth();
            _rage.Remove(unit.Id);
            ForgetLead(unit);
            _units.Remove(unit);
            RemoveGrants(unit.Id);
            tile.Occupant = null;
            unit.Position = previousPosition;
            throw;
        }
    }

    /// <summary>
    /// Movement points this unit can still spend.
    /// The allowance is effective movement counted in plain hexes. A plain that costs more than one point
    /// scales the budget by that cost, so the movement attribute stays the number of open hexes.
    /// Terrain entry limits are enforced separately and do not change the movement attribute.
    /// Points left when the owner's side ends are discarded. The next window starts from the movement stat again.
    /// </summary>
    public int GetRemainingMovement(EntityId unitId)
    {
        Unit unit = RequireUnit(unitId);
        return Math.Max(0, MovementAllowance(unit) - Spent(unitId));
    }

    private Func<HexCoord, int> EntryCost(Unit unit)
    {
        return hex =>
        {
            int cost = Map.GetTile(hex).MovementCost;
            if (Rules.EnemyAdjacentMovementCost > 0 && AdjacentToEnemy(unit, hex))
            {
                cost = RuleLimits.SaturatingAdd(cost, Rules.EnemyAdjacentMovementCost);
            }

            return cost;
        };
    }

    private bool AdjacentToEnemy(Unit mover, HexCoord hex)
    {
        foreach (HexCoord neighbor in hex.Neighbors())
        {
            if (!Map.Contains(neighbor))
            {
                continue;
            }

            EntityId? occupant = Map.GetTile(neighbor).Occupant;
            if (occupant is EntityId id
                && FindUnit(id) is Unit other
                && other.IsAlive
                && !SameSide(other.OwnerId, mover.OwnerId))
            {
                return true;
            }
        }

        return false;
    }

    private int MovementAllowance(Unit unit)
    {
        int hexes = Math.Max(0, GetStatBreakdown(unit.Id).Effective.Movement);
        int plain = _terrain.Get(TerrainType.Plain).MovementCost;
        if (plain <= 1)
        {
            return hexes;
        }

        return RuleLimits.SaturatingMultiply(hexes, plain);
    }

    /// <summary>
    /// Hexes this unit can enter with its remaining movement. The unit's own hex is omitted.
    /// Impassable terrain and tiles where the unit would have to stop on another unit are omitted.
    /// A hidden unit can cross an enemy hex on the way, unless one of its skills prevents passage.
    /// A unit with no usable movement charge has no reachable hexes.
    /// A stunned unit has no reachable hexes.
    /// </summary>
    public IReadOnlyList<HexCoord> GetReachableTiles(EntityId unitId)
    {
        Unit? unit = FindUnit(unitId);
        if (unit is null || !CanRoute(unit) || !HasUsable(unit.Id, UnitActionKind.Movement))
        {
            return [];
        }

        IReadOnlyList<HexCoord> reached = HexPathfinder.FindReachable(
            Map,
            unit.Position,
            GetRemainingMovement(unitId),
            Blocked(unit, allowHiddenStops: true),
            RejectsTransition(unit),
            EntryCost(unit),
            hex => IsHiddenStop(unit, hex));
        var open = new List<HexCoord>(reached.Count);
        foreach (HexCoord hex in reached)
        {
            EntityId? occupant = Map.GetTile(hex).Occupant;
            if (occupant is null || occupant == unit.Id || StandsHiddenFrom(occupant.Value, unit))
            {
                open.Add(hex);
            }
        }

        return open;
    }

    /// <summary>
    /// Shortest legal route to <paramref name="destination"/> that fits the unit's remaining movement.
    /// The route is a preview: occupancy and spent movement stay unchanged.
    /// </summary>
    public bool TryPreviewPath(EntityId unitId, HexCoord destination, out IReadOnlyList<HexCoord> path)
    {
        path = [];
        Unit? unit = FindUnit(unitId);
        if (unit is null || IsStunned(unit) || !CanRoute(unit) || !Map.Contains(destination))
        {
            return false;
        }

        if (destination == unit.Position)
        {
            path = [destination];
            return true;
        }

        if (!HasUsable(unit.Id, UnitActionKind.Movement) || StandsInTheWay(unit, destination))
        {
            return false;
        }

        return HexPathfinder.TryFindPath(
            Map,
            unit.Position,
            destination,
            GetRemainingMovement(unitId),
            Blocked(unit, ambushGoal: IsHiddenStop(unit, destination) ? destination : null),
            out path,
            RejectsTransition(unit),
            EntryCost(unit));
    }

    /// <summary>
    /// Moves a placed unit onto an empty in-bounds hex within its remaining movement.
    /// The route uses the six hex neighbors and pays each entered hex's entry cost.
    /// A hex adjacent to an enemy adds the match's enemy adjacency cost once.
    /// One successful move spends one movement charge. It does not spend an attack or complete normal activation.
    /// A non-naval coastline approach or boundary crossing spends the rest of the allowance on the hex it arrives on.
    /// Neither one ends the player's turn. Impassable hexes block the route.
    /// A hidden unit can cross hexes occupied by enemies. The destination itself stays empty.
    /// A skill that prevents passage blocks that crossing. Allies and buildings still block the route.
    /// When the destination itself holds a hidden enemy, that unit is revealed and the mover takes one morale step.
    /// The mover is left on the last open hex of the route before that destination. A route past the hex does not stop there.
    /// The current hex and <see cref="Unit.Position"/> change together.
    /// Shared hexes are rejected; the rules have no stacking flag.
    /// Moving onto the unit's current hex succeeds and changes nothing.
    /// A rejected move leaves occupancy, spent movement, and both actions untouched.
    /// A stunned unit cannot move, including onto its current hex.
    /// A unit whose side is retreating cannot be ordered. The match moves that unit itself.
    /// </summary>
    public bool TryMoveUnit(EntityId unitId, HexCoord destination)
    {
        return MoveUnit(unitId, destination, commanded: true);
    }

    /// <summary>
    /// Moves a unit. A commanded move is the player's order and rejects a stunned or routing unit.
    /// A retreat move is issued by the match and still walks while the unit is out of the player's control.
    /// </summary>
    private bool MoveUnit(EntityId unitId, HexCoord destination, bool commanded)
    {
        Unit? unit = FindUnit(unitId);
        if (unit is null || !CanRoute(unit) || !Map.Contains(destination))
        {
            return false;
        }

        if (commanded && (IsStunned(unit) || IsRouting(unit.Id)))
        {
            return false;
        }

        HexTile from = Map.GetTile(unit.Position);
        if (destination == unit.Position)
        {
            return true;
        }

        if (!HasUsable(unit.Id, UnitActionKind.Movement))
        {
            return false;
        }

        if (StandsInTheWay(unit, destination))
        {
            return false;
        }

        bool ontoAmbush = IsHiddenStop(unit, destination);
        if (!HexPathfinder.TryFindPath(
                Map,
                unit.Position,
                destination,
                GetRemainingMovement(unitId),
                Blocked(unit, ambushGoal: ontoAmbush ? destination : null),
                out IReadOnlyList<HexCoord> path,
                RejectsTransition(unit),
                EntryCost(unit)))
        {
            return false;
        }

        Unit? revealed = null;
        int landingIndex = path.Count - 1;
        if (ontoAmbush)
        {
            revealed = FindUnit(Map.GetTile(destination).Occupant!.Value);
            landingIndex = Math.Max(0, path.Count - 2);
            while (landingIndex > 0)
            {
                EntityId? earlier = Map.GetTile(path[landingIndex]).Occupant;
                if (earlier is null || earlier == unit.Id)
                {
                    break;
                }

                landingIndex--;
            }
        }

        var travelled = new HexCoord[landingIndex + 1];
        for (int index = 0; index <= landingIndex; index++)
        {
            travelled[index] = path[index];
        }

        bool naval = HasNaval(unit);
        if (!LandWaterTransition.PathIsLegal(Map, travelled, naval))
        {
            return false;
        }

        BoundaryMove boundary = LandWaterTransition.Classify(Map, travelled, naval);
        Func<HexCoord, int> entryCost = EntryCost(unit);
        int cost = 0;
        for (int index = 1; index < travelled.Length; index++)
        {
            cost += entryCost(travelled[index]);
        }

        HexCoord landing = travelled[^1];
        if (landing != unit.Position)
        {
            HexTile to = Map.GetTile(landing);
            from.Occupant = null;
            unit.Position = landing;
            to.Occupant = unit.Id;
        }

        if (revealed is not null)
        {
            _ambushRounds.Remove(revealed.Id);
            _effects.Apply(unit.Id, AmbushShock);
        }
        _movementSpent[unit.Id] = boundary == BoundaryMove.Normal
            ? Spent(unit.Id) + cost
            : MovementAllowance(unit);
        Consume(unit.Id, UnitActionKind.Movement, 1);
        return true;
    }

    /// <summary>
    /// Movement points this unit pays to enter <paramref name="hex"/>.
    /// The result is the tile cost plus <see cref="GameRules.EnemyAdjacentMovementCost"/> when an enemy is adjacent.
    /// One enemy is enough. Another enemy around the same hex does not raise it further. An ally does not raise it.
    /// </summary>
    public int GetEntryCost(EntityId unitId, HexCoord hex)
    {
        Unit unit = RequireUnit(unitId);
        if (!Map.Contains(hex))
        {
            throw new ArgumentOutOfRangeException(nameof(hex), hex, "The position is outside the map.");
        }

        return EntryCost(unit)(hex);
    }

    private Func<HexCoord, HexCoord, bool> RejectsTransition(Unit unit)
    {
        if (HasNaval(unit))
        {
            return static (_, _) => false;
        }

        HexCoord origin = unit.Position;
        bool originOnWater = Map.GetTile(origin).Terrain == TerrainType.Water;
        return (from, to) => LandWaterTransition.RejectsStep(Map, origin, originOnWater, from, to);
    }

    private Func<HexCoord, bool> Blocked(Unit unit, HexCoord? ambushGoal = null, bool allowHiddenStops = false)
    {
        HexCoord origin = unit.Position;
        bool naval = HasNaval(unit);
        bool originOnWater = Map.Contains(origin) && Map.GetTile(origin).Terrain == TerrainType.Water;
        int? waterDistance = _terrain.Get(TerrainType.Water).MaxHexDistance;
        return hex =>
        {
            EntityId? occupant = Map.GetTile(hex).Occupant;
            if (occupant is EntityId occupiedBy && occupiedBy != unit.Id)
            {
                bool hidden = StandsHiddenFrom(occupiedBy, unit);
                bool chosenStop = allowHiddenStops || (ambushGoal is HexCoord goal && hex == goal);
                if (hidden && !chosenStop)
                {
                    return true;
                }

                if (!hidden && !CanPass(unit, occupiedBy))
                {
                    return true;
                }
            }

            if (FindBuildingAt(hex) is not null)
            {
                return true;
            }

            TerrainDefinition destination = _terrain.Get(Map.GetTile(hex).Terrain);
            return TerrainMovementRules.Rejects(destination, waterDistance, naval, originOnWater, origin, hex);
        };
    }

    /// <summary>
    /// True when a unit the mover can see is standing on <paramref name="hex"/>.
    /// A hidden enemy does not stand in the way. The move reveals that enemy if the route steps there.
    /// </summary>
    private bool StandsInTheWay(Unit mover, HexCoord hex)
    {
        EntityId? occupant = Map.GetTile(hex).Occupant;
        return occupant is EntityId occupiedBy
            && occupiedBy != mover.Id
            && !StandsHiddenFrom(occupiedBy, mover);
    }

    /// <summary>
    /// True when a hidden unit may cross this enemy hex.
    /// The destination of a move is still rejected when someone is standing on it.
    /// A skill that prevents passage keeps the hex closed.
    /// </summary>
    private bool CanPass(Unit unit, EntityId occupantId)
    {
        if (!IsAmbushing(unit.Id) || PreventsPassage(unit) || FindUnit(occupantId) is not Unit occupant || !occupant.IsAlive)
        {
            return false;
        }

        return !SameSide(occupant.OwnerId, unit.OwnerId);
    }

    /// <summary>True when one of this unit's skills forbids passing through enemy hexes.</summary>
    private static bool PreventsPassage(Unit unit)
    {
        foreach (Skill skill in unit.Skills)
        {
            if (skill.PreventsPassage)
            {
                return true;
            }
        }

        return false;
    }

    private int Spent(EntityId unitId)
    {
        return _movementSpent.TryGetValue(unitId, out int spent) ? spent : 0;
    }
}
