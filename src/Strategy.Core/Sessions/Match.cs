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

/// <summary>
/// Authoritative state of one battle. Views read it and send commands.
/// Combat, skills, actions, movement, turns, forces, and ambush are separate parts of this type.
/// </summary>
public sealed partial class Match
{
    private readonly List<Unit> _units = [];
    private readonly List<Building> _buildings = [];
    private readonly Dictionary<EntityId, int> _movementSpent = [];
    private readonly List<ActionGrant> _grants = [];
    private readonly HashSet<EntityId> _normalActivationComplete = [];
    private readonly Dictionary<(EntityId Unit, string Skill), int> _skillCooldowns = [];
    private readonly Dictionary<EntityId, string> _chargedActiveSkills = [];
    private readonly Dictionary<EntityId, int> _resource = [];
    private readonly Dictionary<EntityId, int> _rage = [];
    private readonly Dictionary<int, EntityId> _leadByOwner = [];
    private readonly Dictionary<int, HexCoord> _baseByOwner = [];
    private readonly HashSet<int> _routing = [];
    private readonly Dictionary<int, int> _permanentMorale = [];
    private readonly Dictionary<int, int> _levelByOwner = [];
    private readonly Dictionary<EntityId, int> _ambushRounds = [];
    private readonly TurnManager _turns;
    private readonly EffectSystem _effects = new();
    private readonly CombatResolver _combat;
    private readonly TerrainLibrary _terrain;

    /// <summary>
    /// Starts a battle on turn 1, player 0, start phase. No effect tick runs during construction.
    /// <paramref name="terrain"/> supplies combat modifiers and the water distance cap. Null uses the built-in rules.
    /// </summary>
    public Match(GameRules rules, GameMap map, TerrainLibrary? terrain = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(map);
        rules.Validate();
        Rules = rules;
        Map = map;
        _terrain = terrain ?? new TerrainLibrary();
        _turns = new TurnManager(rules.MaxPlayers, rules.MaxTurns);
        _combat = new CombatResolver(_effects, rules);
    }

    /// <summary>Rules captured for this battle.</summary>
    public GameRules Rules { get; }

    /// <summary>Battlefield. Occupancy changes only through placement and movement commands.</summary>
    public GameMap Map { get; }

    /// <summary>Units currently in the battle, in placement order.</summary>
    public IReadOnlyList<Unit> Units => _units;

    /// <summary>Buildings currently in the battle, in placement order.</summary>
    public IReadOnlyList<Building> Buildings => _buildings;

    /// <summary>One-based round. It increases after every player has finished End.</summary>
    public int TurnNumber => _turns.TurnNumber;

    /// <summary>Zero-based index of the player whose phase is current.</summary>
    public int ActivePlayerIndex => _turns.ActivePlayerIndex;

    /// <summary>Phase inside the active player's turn.</summary>
    public TurnPhase Phase => _turns.Phase;

    /// <summary>True once the round counter has moved past the configured maximum.</summary>
    public bool IsComplete => _turns.IsComplete;

    /// <summary>Finds a unit by identity, or null when it is not in this battle.</summary>
    public Unit? FindUnit(EntityId unitId)
    {
        foreach (Unit unit in _units)
        {
            if (unit.Id == unitId)
            {
                return unit;
            }
        }

        return null;
    }

    /// <summary>Finds the unit standing on a tile, or null when the tile is empty or outside the map.</summary>
    public Unit? FindUnitAt(HexCoord position)
    {
        if (!Map.Contains(position))
        {
            return null;
        }

        EntityId? occupant = Map.GetTile(position).Occupant;
        return occupant is EntityId unitId ? FindUnit(unitId) : null;
    }

    /// <summary>
    /// Base stats, maximum HP, current HP, and each dynamic modifier layer.
    /// Moving, buff expiration, and morale changes are visible the next time this is read.
    /// </summary>
    public StatBreakdown GetStatBreakdown(EntityId unitId)
    {
        Unit unit = RequireUnit(unitId);
        if (unit.BattleStats is not StatSheet sheet)
        {
            throw new InvalidOperationException($"Unit {unitId} has no battle stats.");
        }

        UnitTerrainContext context = GetTerrainContext(unitId);
        return sheet.Evaluate(_effects, context.Modifier, context.Definition.Terrain, MoraleSteps(unit));
    }

    /// <summary>
    /// Terrain for the hex this unit occupies. The modifier is calculated from that hex,
    /// so a later move produces a different context.
    /// </summary>
    public UnitTerrainContext GetTerrainContext(EntityId unitId)
    {
        Unit unit = RequireUnit(unitId);
        bool naval = HasNaval(unit);
        if (!Map.Contains(unit.Position))
        {
            return new UnitTerrainContext(unit, unit.Position, _terrain.Get(TerrainType.Plain), naval, TerrainModifier.None);
        }

        HexTile tile = Map.GetTile(unit.Position);
        TerrainDefinition definition = _terrain.Get(tile.Terrain);
        return new UnitTerrainContext(unit, tile.Position, definition, naval, TerrainRuleResolver.Resolve(definition, naval));
    }

    /// <summary>
    /// Morale steps from enemies and mountains around <paramref name="unit"/>.
    /// Adjacent enemies on a lane are one step down, and another lane does not add a second step. A mountain is not an enemy and does not form that lane.
    /// Every adjacent hex that is a mountain or holds an enemy is two steps down.
    /// The result is morale, not a debuff, and resist does not ignore it.
    /// </summary>
    private int PositionMoraleSteps(Unit unit)
    {
        return PositionMorale.Steps(unit.Position, neighbor =>
        {
            if (!Map.Contains(neighbor))
            {
                return default;
            }

            HexTile tile = Map.GetTile(neighbor);
            EntityId? occupant = tile.Occupant;
            bool enemy = occupant is EntityId id
                && FindUnit(id) is Unit other
                && other.OwnerId != unit.OwnerId;
            return new AdjacentHex(enemy, tile.Terrain == TerrainType.Mountain);
        });
    }

    /// <summary>Position steps plus the permanent step from a fallen lead. Both are morale.</summary>
    private int MoraleSteps(Unit unit)
    {
        int permanent = _permanentMorale.TryGetValue(unit.OwnerId, out int steps) ? steps : 0;
        return checked(PositionMoraleSteps(unit) + permanent);
    }

    private bool CanRoute(Unit unit)
    {
        return Map.Contains(unit.Position) && Map.GetTile(unit.Position).Occupant == unit.Id;
    }

    private bool HasNaval(Unit unit)
    {
        string? passiveId = _terrain.Get(TerrainType.Water).NavalPassiveId;
        if (passiveId is null)
        {
            return false;
        }

        foreach (AppliedEffect effect in _effects.GetEffects(unit.Id))
        {
            if (effect.Definition.Type == EffectType.Passive && effect.Definition.Id == passiveId)
            {
                return true;
            }
        }

        return false;
    }

    private Unit RequireUnit(EntityId unitId)
    {
        return FindUnit(unitId)
            ?? throw new ArgumentException($"Unit {unitId} is not in this match.", nameof(unitId));
    }

    /// <summary>True when this unit's morale total is at or below the bottom effect rank.</summary>
    private bool IsStunned(Unit unit)
    {
        return unit.BattleStats is not null && MoraleRank.FromTotal(GetStatBreakdown(unit.Id).MoraleScore).IsStunned;
    }

    /// <summary>True when this unit's morale total is at or above the top effect rank.</summary>
    private bool ResistsDebuffs(Unit unit)
    {
        return unit.BattleStats is not null && MoraleRank.FromTotal(GetStatBreakdown(unit.Id).MoraleScore).ResistsDebuffs;
    }
}
