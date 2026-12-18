using Strategy.Ai;
using Strategy.Ai.Command;
using Strategy.Ai.Debug;
using Strategy.Content;
using Strategy.Content.Catalog;
using Strategy.Content.Maps;
using Strategy.Core.Buildings;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;

namespace Strategy.Client.Battlefield;

/// <summary>A unit the session placed, with the owner used to color that force.</summary>
public readonly record struct PlacedUnit(EntityId Id, int OwnerId);

/// <summary>
/// One playable battle. Content supplies the map, terrain, buildings, and units.
/// The match applies the rules. The tactical commander plays every automated side.
/// </summary>
public sealed class BattlefieldSession
{
    /// <summary>The owner commanded by clicks. Every other owner is played by the commander.</summary>
    public const int PlayerOwner = 0;

    private const int DecisionsPerFrame = 8;
    private const double CampaignStepSeconds = 0.35;

    private readonly BattleManager _commander;
    private readonly HashSet<int> _campaignOwners = [];
    private int _heldTurn = -1;
    private int _heldPlayer = -1;
    private TurnPhase _heldPhase;
    private int _alliesIdleTurn = -1;
    private int _alliesIdleSide = -1;
    private double _campaignWait;

    private BattlefieldSession(Match match, string? loadError, IReadOnlyList<PlacedUnit> placed, ISideCommander commander)
    {
        Match = match;
        LoadError = loadError;
        Placed = placed;
        _commander = new BattleManager(commander);
    }

    /// <summary>The battle being played.</summary>
    public Match Match { get; }

    /// <summary>Why content did not load, or null when the authored battle is in play.</summary>
    public string? LoadError { get; }

    /// <summary>Units placed from the map. Empty when the fallback field is in play.</summary>
    public IReadOnlyList<PlacedUnit> Placed { get; }

    /// <summary>True when every owner except the human is played by the commander.</summary>
    public bool EnemyAuto { get; set; } = true;

    /// <summary>True when every owner, including the human, is played until the match ends.</summary>
    public bool CampaignAuto { get; set; }

    /// <summary>
    /// True when several players share a side's action window.
    /// Campaign play leaves this false, so a side acts until it ends the phase.
    /// </summary>
    public bool Multiplayer { get; set; }

    /// <summary>The commander that plays an automated side.</summary>
    public BattleManager Manager => _commander;

    /// <summary>Orders, results, and rosters written while this battle is played.</summary>
    public DebugLog Log { get; } = new();

    /// <summary>
    /// True when the active side should be played by <see cref="Manager"/>.
    /// A rejected order leaves the side with the player until the phase changes.
    /// Clicks order only the human's units. The commander plays every other owner.
    /// </summary>
    public bool ActiveSideIsAutomated =>
        !Match.IsComplete
        && !Held()
        && (CampaignAuto || (EnemyAuto && !Match.SideIsActive(0)));

    /// <summary>
    /// Opens the authored battle in <paramref name="dataDirectory"/>.
    /// A missing or invalid directory still returns a session, on an empty fallback field, with <see cref="LoadError"/> set.
    /// </summary>
    public static BattlefieldSession Open(string dataDirectory, ISideCommander? commander = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        commander ??= new TacticalCommander();
        var ids = new EntityIdGenerator();
        if (!ContentCatalog.TryLoad(dataDirectory, out ContentCatalog? catalog, out string? error) || catalog is null)
        {
            Match fallback = new(
                new GameRules { MaxPlayers = 2, MaxTurns = GameRules.TurnCap },
                CreateFallbackMap(),
                sides: BattleSides.Split(2));
            return new BattlefieldSession(fallback, error ?? "Game data did not load.", [], commander);
        }

        string mapId = catalog.MapIds[0];
        BattleSides sides = BattleSides.Split(catalog.Rules.MaxPlayers);
        var match = new Match(catalog.Rules, catalog.CreateMap(mapId), catalog.Terrain, sides);
        foreach (BuildingPlacement placement in catalog.GetBuildings(mapId))
        {
            match.TryPlaceBuilding(new Building(ids.Next(), placement.Kind, placement.OwnerId), placement.Position);
        }

        var placed = new List<PlacedUnit>();
        foreach (UnitDeployment deployment in catalog.GetDeployments(mapId))
        {
            if (!catalog.UnitTypeIds.Contains(deployment.UnitTypeId))
            {
                continue;
            }

            var unit = catalog.CreateUnit(deployment.UnitTypeId, ids.Next(), deployment.OwnerId);
            if (match.TryPlaceUnit(unit, deployment.Position, catalog.GetUnitEffects(deployment.UnitTypeId)))
            {
                placed.Add(new PlacedUnit(unit.Id, deployment.OwnerId));
            }
        }

        return new BattlefieldSession(match, loadError: null, placed, commander);
    }

    /// <summary>
    /// Plays the automated side when one is due.
    /// Campaign mode waits between orders so the view can show each step. Enemy mode plays as soon as that side is active.
    /// Returns true when an order was issued.
    /// </summary>
    public bool TryStepAutomated(double elapsedSeconds)
    {
        if (Match.IsComplete || Held())
        {
            return false;
        }

        if (!ActiveSideIsAutomated && !HumanAlliesCanAct())
        {
            return false;
        }

        if (CampaignAuto)
        {
            _campaignWait -= elapsedSeconds;
            if (_campaignWait > 0)
            {
                return false;
            }

            _campaignWait = CampaignStepSeconds;
        }

        return PlayAutomated();
    }

    /// <summary>Lets the next campaign order play on the following step.</summary>
    public void ReleasePace()
    {
        _campaignWait = 0;
    }

    /// <summary>
    /// Plays the automated owners. Campaign mode issues one order, then returns so the view can show it.
    /// Enemy mode plays the other side, and any owner on the human side except the player.
    /// </summary>
    public bool PlayAutomated()
    {
        if (Held())
        {
            return false;
        }

        BattleOutcome outcome;
        try
        {
            outcome = PlayAutomatedOwners();
        }
        catch (Exception exception) when (exception is OverflowException or IOException)
        {
            Hold();
            Log.Write("battle", "Stopped. Automation hit a limit.");
            SaveLog();
            return false;
        }

        SaveLog();
        if (outcome.Rejected && !Match.IsComplete)
        {
            Hold();
        }

        if (outcome.Decisions == 0 && HumanAlliesCanAct())
        {
            _alliesIdleTurn = Match.TurnNumber;
            _alliesIdleSide = Match.ActiveSide;
        }

        return outcome.Decisions > 0;
    }

    private bool HumanAlliesCanAct()
    {
        if (!EnemyAuto || CampaignAuto || Match.Phase != TurnPhase.Action || !Match.SideIsActive(PlayerOwner))
        {
            return false;
        }

        if (_alliesIdleTurn == Match.TurnNumber && _alliesIdleSide == Match.ActiveSide)
        {
            return false;
        }

        foreach (int owner in Match.PlayersOn(Match.ActiveSide))
        {
            if (owner != PlayerOwner)
            {
                return true;
            }
        }

        return false;
    }

    private BattleOutcome PlayAutomatedOwners()
    {
        if (CampaignAuto)
        {
            if (_campaignOwners.Count != Match.Rules.MaxPlayers)
            {
                _campaignOwners.Clear();
                for (int owner = 0; owner < Match.Rules.MaxPlayers; owner++)
                {
                    _campaignOwners.Add(owner);
                }
            }

            return Manager.Play(Match, _campaignOwners, decisionLimit: 1, Log);
        }

        if (Match.SideIsActive(PlayerOwner))
        {
            var allies = new HashSet<int>();
            foreach (int owner in Match.PlayersOn(Match.ActiveSide))
            {
                if (owner != PlayerOwner)
                {
                    allies.Add(owner);
                }
            }

            return Manager.PlayActions(Match, allies, decisionLimit: 1, Log);
        }

        return Manager.PlayTurn(Match, Match.ActivePlayerIndex, DecisionsPerFrame, Log);
    }

    private bool Held()
    {
        return _heldTurn == Match.TurnNumber && _heldPlayer == Match.ActivePlayerIndex && _heldPhase == Match.Phase;
    }

    private void Hold()
    {
        _heldTurn = Match.TurnNumber;
        _heldPlayer = Match.ActivePlayerIndex;
        _heldPhase = Match.Phase;
    }

    /// <summary>Records the forces currently on the field.</summary>
    public void WriteOpening()
    {
        Log.Write("battle", LoadError ?? $"{Match.Map.Name} opened.");
        if (LoadError is null)
        {
            BattleLog.WriteRoster(Log, Match);
        }
    }

    /// <summary>Writes <see cref="Log"/> to logs/battlefield.log beside the executable.</summary>
    public void SaveLog()
    {
        try
        {
            Log.Save(Path.Combine(AppContext.BaseDirectory, "logs", "battlefield.log"));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static GameMap CreateFallbackMap()
    {
        const int width = 8;
        const int height = 6;
        var tiles = new List<MapTile>(width * height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                tiles.Add(new MapTile(HexCoord.FromOddR(x, y), TerrainType.Plain, 1));
            }
        }

        return new GameMap("fallback", "Test Field", width, height, tiles);
    }
}
