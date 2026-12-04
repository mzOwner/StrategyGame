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
    private readonly Dictionary<int, int> _levelByOwner = [];
    private readonly Dictionary<EntityId, int> _ambushRounds = [];
    private readonly HashSet<int> _deployedSides = [];
    private bool _baseWasPlaced;
    private bool _decided;
    private bool _judged;
    private int? _winner;
    private readonly TurnManager _turns;
    private readonly EffectSystem _effects = new();
    private readonly CombatResolver _combat;
    private readonly TerrainLibrary _terrain;

    /// <summary>
    /// Starts a battle on turn 1, side 0, start phase. No effect tick runs during construction.
    /// <paramref name="terrain"/> supplies combat modifiers and the water distance cap. Null uses the built-in rules.
    /// <paramref name="sides"/> is the membership chosen before this battle. Null seats player 0 opposite the other players.
    /// </summary>
    public Match(GameRules rules, GameMap map, TerrainLibrary? terrain = null, BattleSides? sides = null)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(map);
        rules.Validate();
        sides ??= BattleSides.Split(rules.MaxPlayers);
        if (sides.PlayerCount != rules.MaxPlayers)
        {
            throw new ArgumentException("Side assignment must seat every player.", nameof(sides));
        }

        Rules = rules;
        Map = map;
        Sides = sides;
        _terrain = terrain ?? new TerrainLibrary();
        _turns = new TurnManager(SideCount(sides), rules.MaxTurns);
        _combat = new CombatResolver(_effects, rules);
    }

    /// <summary>Rules captured for this battle.</summary>
    public GameRules Rules { get; }

    /// <summary>Side membership chosen before this battle. Players on one side are allies.</summary>
    public BattleSides Sides { get; }

    /// <summary>Battlefield. Occupancy changes only through placement and movement commands.</summary>
    public GameMap Map { get; }

    /// <summary>Units currently in the battle, in placement order.</summary>
    public IReadOnlyList<Unit> Units => _units;

    /// <summary>Buildings currently in the battle, in placement order.</summary>
    public IReadOnlyList<Building> Buildings => _buildings;

    /// <summary>One-based round. It increases after every side has finished End.</summary>
    public int TurnNumber => _turns.TurnNumber;

    /// <summary>The side whose window is open.</summary>
    public int ActiveSide => _turns.ActiveSide;

    /// <summary>The first player seated on <see cref="ActiveSide"/>.</summary>
    public int ActivePlayerIndex => PlayersOn(ActiveSide)[0];

    /// <summary>Phase inside the active side's window.</summary>
    public TurnPhase Phase => _turns.Phase;

    /// <summary>True when <paramref name="ownerId"/> is seated on the side whose window is open.</summary>
    public bool SideIsActive(int ownerId)
    {
        return Sides.SideOf(ownerId) == ActiveSide;
    }

    /// <summary>Players seated on <paramref name="side"/>, in player order.</summary>
    public IReadOnlyList<int> PlayersOn(int side)
    {
        return Sides.PlayersOn(side);
    }

    /// <summary>
    /// True when the round counter has passed the maximum, a side that fielded units has none left,
    /// or every base that was placed has been destroyed.
    /// </summary>
    public bool IsComplete => _decided || _turns.IsComplete;

    /// <summary>
    /// Side that won, once the battle is complete. Null while the battle continues, and null when the result is a draw.
    /// A side with no living units loses. Otherwise the greater fighting power of the side wins, including when the turn cap ends the battle.
    /// </summary>
    public int? Winner => _winner;

    private static int SideCount(BattleSides sides)
    {
        for (int player = 0; player < sides.PlayerCount; player++)
        {
            if (sides.SideOf(player) == 1)
            {
                return 2;
            }
        }

        return 1;
    }

    /// <summary>True when both seated players were assigned to the same side before the battle.</summary>
    public bool SameSide(int leftOwner, int rightOwner)
    {
        return Sides.SameSide(leftOwner, rightOwner);
    }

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
        return PositionMoraleSteps(unit, unit.Position);
    }

    /// <summary>Morale steps from enemies and mountains around <paramref name="position"/>.</summary>
    private int PositionMoraleSteps(Unit unit, HexCoord position)
    {
        return PositionMorale.Steps(position, neighbor =>
        {
            if (!Map.Contains(neighbor))
            {
                return default;
            }

            HexTile tile = Map.GetTile(neighbor);
            EntityId? occupant = tile.Occupant;
            bool enemy = occupant is EntityId id
                && FindUnit(id) is Unit other
                && other.IsAlive
                && !SameSide(other.OwnerId, unit.OwnerId);
            return new AdjacentHex(enemy, tile.Terrain == TerrainType.Mountain);
        });
    }

    /// <summary>Morale steps from enemies and mountains around the unit. A fallen lead is a separate effect.</summary>
    private int MoraleSteps(Unit unit)
    {
        return PositionMoraleSteps(unit);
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

    /// <summary>
    /// Ends the battle when a side that fielded units has none left, or when every placed base is gone.
    /// A side that has not fielded a unit is not eliminated for having an empty roster.
    /// A battle that never placed a base does not end for lack of one.
    /// </summary>
    private void Conclude()
    {
        if (_decided)
        {
            return;
        }

        foreach (int side in _deployedSides)
        {
            if (!SideHasLivingUnit(side))
            {
                _decided = true;
                break;
            }
        }

        if (!_decided && _baseWasPlaced && !HasBase())
        {
            _decided = true;
        }

        if (_decided)
        {
            Judge();
        }
    }

    private bool SideHasLivingUnit(int side)
    {
        foreach (Unit unit in _units)
        {
            if (unit.IsAlive && Sides.SideOf(unit.OwnerId) == side)
            {
                return true;
            }
        }

        return false;
    }

    private bool HasBase()
    {
        foreach (Building building in _buildings)
        {
            if (building.Kind == BuildingKind.Base)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Fighting power of every living unit owned by <paramref name="ownerId"/>.
    /// A unit contributes its owner's level multiplied by its current health, range, and its damage, defense,
    /// accuracy, evasion, movement, critical, and mental. Those stats include the general and the unit's items.
    /// </summary>
    public int GetFightingPower(int ownerId)
    {
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        int level = GetLevel(ownerId);
        int total = 0;
        foreach (Unit unit in _units)
        {
            if (unit.OwnerId != ownerId || !unit.IsAlive)
            {
                continue;
            }

            total = RuleLimits.SaturatingAdd(total, FightingPower(unit, level));
        }

        return total;
    }

    /// <summary>Fighting power of every living unit on <paramref name="side"/>, summed across that side's players.</summary>
    public int GetSideFightingPower(int side)
    {
        if ((uint)side >= BattleSides.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(side), side, "A side is 0 or 1.");
        }

        int total = 0;
        for (int owner = 0; owner < Sides.PlayerCount; owner++)
        {
            if (Sides.SideOf(owner) == side)
            {
                total = RuleLimits.SaturatingAdd(total, GetFightingPower(owner));
            }
        }

        return total;
    }

    /// <summary>Names the winning side once the battle is over. Equal side power, with no sole surviving side, is a draw.
    /// Units still in the battle, and the generals riding them, then earn the closing experience. The winning side receives twice that pay.</summary>
    private void Judge()
    {
        if (_judged || !IsComplete)
        {
            return;
        }

        _judged = true;
        int survivors = 0;
        int survivor = 0;
        int? leader = null;
        int best = -1;
        int leaders = 0;
        for (int side = 0; side < BattleSides.Count; side++)
        {
            if (SideHasLivingUnit(side))
            {
                survivors++;
                survivor = side;
            }

            int power = GetSideFightingPower(side);
            if (power > best)
            {
                best = power;
                leader = side;
                leaders = 1;
            }
            else if (power == best)
            {
                leaders++;
            }
        }

        if (survivors == 1)
        {
            _winner = survivor;
        }
        else
        {
            _winner = leaders == 1 ? leader : null;
        }

        AwardBattleExperience();
    }

    /// <summary>Level times the unit's current health, range, and combat stats, including items.</summary>
    private static int FightingPower(Unit unit, int level)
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
        return RuleLimits.SaturatingMultiply(level, body);
    }
}
