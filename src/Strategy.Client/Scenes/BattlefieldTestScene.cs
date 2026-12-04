using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Strategy.Core.Buildings;
using Strategy.Core.Combat;
using Strategy.Content;
using Strategy.Core.Stats;
using Strategy.Core.Entities;
using Strategy.Core.Maps;
using Strategy.Core.Rules;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;
using Strategy.Engine.Animation;
using Strategy.Engine.Graphics;
using Strategy.Engine.Input;
using Strategy.Engine.Scenes;
using Strategy.Engine.UI;

namespace Strategy.Client.Scenes;

/// <summary>
/// First playable screen. It draws a battlefield from JSON, with no imported art.
/// </summary>
public sealed class BattlefieldTestScene : IScene
{
    /// <summary>Distance from a hex center to a vertex, in world pixels.</summary>
    public const float HexSize = 36f;

    private static readonly Color Grid = new(18, 22, 28);
    private static readonly Color Plain = new(46, 58, 70);
    private static readonly Color PlainAlt = new(40, 51, 62);
    private static readonly Color Forest = new(62, 92, 69);
    private static readonly Color Mountain = new(96, 102, 112);
    private static readonly Color Water = new(47, 84, 112);
    private static readonly Color Hill = new(128, 86, 68);
    private static readonly Color Reachable = new(92, 168, 112, 120);
    private static readonly Color Gold = new(196, 163, 90);
    private static readonly Color Ivory = new(231, 225, 209);
    private static readonly Color OwnerOne = new(196, 163, 90);
    private static readonly Color OwnerTwo = new(168, 84, 78);
    private static readonly Color[] OwnerColors = [OwnerOne, OwnerTwo];
    private static readonly Color PanelColor = new(16, 20, 26, 230);

    private readonly Dictionary<EntityId, Color> _colors = [];
    private readonly EntityIdGenerator _ids = new();
    private readonly UIManager _ui = new();
    private readonly UIPanel _panel = new();
    private readonly UILabel _title = new();
    private readonly UILabel _details = new();

    private SceneContext _context = null!;
    private Match _match = null!;
    private HexRenderer _hex = null!;
    private Texture2D? _pulseTexture;
    private AnimationPlayer? _pulse;
    private readonly HashSet<HexCoord> _reachable = [];
    private EntityId? _selectedUnitId;
    private HexCoord? _selectedTile;
    private HexCoord? _hover;
    private IReadOnlyList<HexCoord> _route = [];
    private string? _loadError;
    private int _skillIndex = -1;

    /// <inheritdoc />
    public string Name => "Battlefield Test";

    /// <inheritdoc />
    public void Load(SceneContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
        _colors.Clear();

        string dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        if (!ContentCatalog.TryLoad(dataDirectory, out ContentCatalog? catalog, out string? error) || catalog is null)
        {
            _loadError = error ?? "Game data did not load.";
            _match = new Match(new GameRules { MaxPlayers = 2, MaxTurns = 30 }, CreateFallbackMap());
        }
        else
        {
            _loadError = null;
            _match = new Match(catalog.Rules, catalog.CreateMap(catalog.MapIds[0]), catalog.Terrain);
            foreach (BuildingPlacement placement in catalog.GetBuildings(catalog.MapIds[0]))
            {
                _match.TryPlaceBuilding(new Building(_ids.Next(), placement.Kind, placement.OwnerId), placement.Position);
            }

            foreach (UnitDeployment deployment in catalog.GetDeployments(catalog.MapIds[0]))
            {
                Place(catalog, deployment.UnitTypeId, deployment.Position, deployment.OwnerId, OwnerColor(deployment.OwnerId));
            }
        }

        _selectedUnitId = _match.Units.Count > 0 ? _match.Units[0].Id : null;
        _selectedTile = _selectedUnitId is EntityId selectedId ? _match.FindUnit(selectedId)?.Position : null;
        _hex = new HexRenderer(context.Resources, HexSize);
        CenterCamera();

        _pulseTexture = CreatePulseTexture(context);
        AnimationClip clip = new("unit-pulse", 8, 8, 4, 0.18f, loop: true);
        _pulse = context.Animations.GetOrCreate("unit-pulse");
        _pulse.Play(clip);

        _title.Text = "STRATEGY";
        _title.Foreground = Gold;
        _title.Scale = 3;
        _title.Bounds = new Rectangle(32, 28, 280, 28);

        _details.Foreground = Ivory;
        _details.Scale = 2;
        _details.Bounds = new Rectangle(32, 62, 980, 120);

        _panel.Bounds = new Rectangle(16, 16, 1040, 196);
        _panel.Background = PanelColor;
        _panel.Border = Gold;
        _panel.BorderThickness = 2;
        _panel.Children.Clear();
        _panel.Children.Add(_title);
        _panel.Children.Add(_details);
        _ui.Root = _panel;
        RefreshHud();
    }

    /// <inheritdoc />
    public void Unload()
    {
        _colors.Clear();
        _selectedUnitId = null;
        _ui.Root = null;
    }

    /// <inheritdoc />
    public void Update(GameTime gameTime)
    {
        ArgumentNullException.ThrowIfNull(gameTime);
        UpdateCamera(gameTime);
        UpdatePointer();
        if (_context.Input.IsKeyPressed(Keys.Enter))
        {
            _match.TryAdvancePhase();
            _skillIndex = -1;
        }

        if (_context.Input.IsKeyPressed(Keys.F)
            && _selectedUnitId is EntityId finishing
            && BattlefieldCommands.TryFinish(_match, finishing))
        {
            _skillIndex = -1;
        }

        if (_context.Input.IsKeyPressed(Keys.H) && _selectedUnitId is EntityId ambusher && _match.FindUnit(ambusher) is Unit hidden)
        {
            if (BattlefieldCommands.CanCommand(_match, hidden) && !_match.IsAmbushing(ambusher))
            {
                _match.TryEnterAmbush(ambusher);
            }

            _skillIndex = -1;
        }

        for (int digit = 1; digit <= 9; digit++)
        {
            if (_context.Input.IsKeyPressed((Keys)((int)Keys.D0 + digit)))
            {
                _skillIndex = digit - 1;
            }
        }

        _ui.Update(_context.Input);
        RefreshMovementOverlay();
        RefreshHud();
    }

    /// <inheritdoc />
    public void Draw(GameTime gameTime)
    {
        SpriteRenderer sprites = _context.Sprites;
        sprites.Begin(_context.Camera);
        try
        {
            DrawWorld(sprites);
        }
        finally
        {
            sprites.End();
        }

        sprites.Begin(camera: null);
        try
        {
            _ui.Draw(sprites);
        }
        finally
        {
            sprites.End();
        }
    }

    private void Place(ContentCatalog catalog, string unitTypeId, HexCoord position, int ownerId, Color color)
    {
        if (!catalog.UnitTypeIds.Contains(unitTypeId))
        {
            return;
        }

        Unit unit = catalog.CreateUnit(unitTypeId, _ids.Next(), ownerId);
        if (_match.TryPlaceUnit(unit, position, catalog.GetUnitEffects(unitTypeId)))
        {
            _colors[unit.Id] = color;
        }
    }

    private void CenterCamera()
    {
        GetMapBounds(out float minX, out float minY, out float maxX, out float maxY);
        float mapCenterX = (minX + maxX) * 0.5f;
        float mapCenterY = (minY + maxY) * 0.5f;
        const float hudBottom = 220f;
        float viewportHeight = _context.GraphicsDevice.Viewport.Height;
        float openCenterY = (hudBottom + viewportHeight) * 0.5f;
        float screenCenterY = viewportHeight * 0.5f;
        _context.Camera.Position = new Vector2(mapCenterX, mapCenterY - (openCenterY - screenCenterY));
        _context.Camera.Zoom = 1f;
    }

    private void UpdateCamera(GameTime gameTime)
    {
        var direction = Vector2.Zero;
        if (_context.Input.IsKeyDown(Keys.Left) || _context.Input.IsKeyDown(Keys.A))
        {
            direction.X -= 1f;
        }

        if (_context.Input.IsKeyDown(Keys.Right) || _context.Input.IsKeyDown(Keys.D))
        {
            direction.X += 1f;
        }

        if (_context.Input.IsKeyDown(Keys.Up) || _context.Input.IsKeyDown(Keys.W))
        {
            direction.Y -= 1f;
        }

        if (_context.Input.IsKeyDown(Keys.Down) || _context.Input.IsKeyDown(Keys.S))
        {
            direction.Y += 1f;
        }

        if (direction.LengthSquared() > 0f)
        {
            direction.Normalize();
            float speed = 520f / _context.Camera.Zoom;
            _context.Camera.Move(direction * speed * (float)gameTime.ElapsedGameTime.TotalSeconds);
        }

        int notches = Math.Clamp(_context.Input.ScrollDelta / 120, -4, 4);
        if (notches != 0)
        {
            _context.Camera.Zoom += notches * 0.1f;
        }
    }

    private void UpdatePointer()
    {
        if (_panel.Contains(_context.Input.MousePosition))
        {
            _hover = null;
            return;
        }

        HexCoord position = HexInteraction.PickHex(_context.Camera, _context.Input.MousePosition, HexSize);
        _hover = _match.Map.Contains(position) ? position : null;

        if (_context.Input.IsLeftClick && _hover is HexCoord selected)
        {
            BattlefieldAction action = BattlefieldCommands.Interpret(_match, _selectedUnitId, _skillIndex, selected);
            switch (action.Verb)
            {
                case BattlefieldVerb.Move when action.ActorId is EntityId moverId && _match.TryMoveUnit(moverId, selected):
                    _selectedTile = _match.FindUnit(moverId)?.Position;
                    return;
                case BattlefieldVerb.Attack when action.ActorId is EntityId attackerId
                    && action.TargetId is EntityId defenderId
                    && ResolveAttack(attackerId, defenderId):
                    _selectedUnitId = attackerId;
                    _selectedTile = _match.FindUnit(attackerId)?.Position;
                    _skillIndex = -1;
                    return;
                case BattlefieldVerb.UseSkill when action.ActorId is EntityId casterId
                    && action.TargetId is EntityId targetId
                    && action.SkillId is string skillId
                    && _match.TryUseSkill(casterId, skillId, targetId):
                    _selectedUnitId = casterId;
                    _selectedTile = _match.FindUnit(casterId)?.Position;
                    _skillIndex = -1;
                    return;
            }

            _selectedTile = selected;
            Unit? seen = _match.FindUnitAt(selected);
            _selectedUnitId = seen is not null && _match.IsVisibleTo(seen.Id, _match.ActivePlayerIndex) ? seen.Id : null;
            _skillIndex = -1;
        }
    }

    /// <summary>Strikes the unit on the target, or destroys an enemy supply building.</summary>
    private bool ResolveAttack(EntityId attackerId, EntityId targetId)
    {
        if (_match.FindUnit(targetId) is not null)
        {
            return _match.TryAttack(attackerId, targetId, out _);
        }

        return _match.TryDestroyBuilding(attackerId, targetId);
    }

    private void RefreshMovementOverlay()
    {
        _reachable.Clear();
        _route = [];
        if (_selectedUnitId is not EntityId id || _match.FindUnit(id) is not Unit unit || !BattlefieldCommands.CanCommand(_match, unit))
        {
            return;
        }

        foreach (HexCoord tile in _match.GetReachableTiles(id))
        {
            _reachable.Add(tile);
        }

        if (_hover is HexCoord hover
            && _reachable.Contains(hover)
            && _match.TryPreviewPath(id, hover, out IReadOnlyList<HexCoord> path))
        {
            _route = path;
        }
    }

    private static Color OwnerColor(int ownerId)
    {
        return OwnerColors[Math.Abs(ownerId) % OwnerColors.Length];
    }

    private void RefreshHud()
    {
        string phaseLine = _match.IsComplete
            ? "MATCH COMPLETE"
            : $"TURN {_match.TurnNumber}   PLAYER {_match.ActivePlayerIndex + 1}   {_match.Phase}";

        string subject = DescribeSelection();
        string notice = _loadError is null ? phaseLine : Trim(_loadError, 64);
        _details.Text = $"{_match.Map.Name}\n{notice}\n{subject}\n1-9 SKILL   F FINISH   H AMBUSH   CLICK MOVE / ATTACK   ENTER";
        _details.Foreground = _loadError is null ? Ivory : new Color(214, 164, 122);
    }

    private string DescribeSelection()
    {
        if (_selectedTile is not HexCoord position || !_match.Map.Contains(position))
        {
            return "CLICK A TILE";
        }

        if (_selectedUnitId is EntityId selectedId
            && _match.FindUnit(selectedId) is Unit unit
            && unit.IsAlive
            && unit.Position == position
            && _match.IsVisibleTo(unit.Id, _match.ActivePlayerIndex))
        {
            StatBreakdown stats = _match.GetStatBreakdown(unit.Id);
            CombatPreview combat = _match.GetCombatPreview(unit.Id);
            string actions = BattlefieldCommands.DescribeActions(_match, unit, _skillIndex);
            MoraleRank moraleRank = MoraleRank.FromTotal(combat.Morale);
            string moraleState = moraleRank.IsStunned ? " STUNNED" : moraleRank.ResistsDebuffs ? " RESIST" : "";
            if (_match.IsRouting(unit.Id))
            {
                moraleState += " ROUT";
            }
            string statsLine = string.Join("  ",
            [
                FormatStat("ATK", stats.Base.Damage, stats.Bonus.Damage),
                FormatStat("BLK", stats.Base.Defense, stats.Bonus.Defense),
                FormatStat("ACC", stats.Base.Accuracy, stats.Bonus.Accuracy),
                FormatStat("EVA", stats.Base.Evasion, stats.Bonus.Evasion),
                FormatStat("CRT", stats.Base.Critical, stats.Bonus.Critical),
                FormatStat("MOV", stats.Base.Movement, stats.Bonus.Movement)
            ]);
            return $"{position.Q},{position.R}  {unit.Name}  HP {stats.CurrentHp}/{stats.MaximumHp}  RAGE {combat.Rage}/{combat.RageCapacity}  MORALE {combat.Morale}{moraleState}\n{statsLine}\n{actions}";
        }

        return DescribeTile(position);
    }

    /// <summary>Base stat, then the combined terrain, morale, and effect bonus added to it.</summary>
    private static string FormatStat(string label, int baseValue, int bonus)
    {
        return $"{label} {baseValue} {bonus.ToString("+0;-0;+0")}";
    }

    private string DescribeTile(HexCoord position)
    {
        HexTile tile = _match.Map.GetTile(position);
        string terrainMovement = tile.Passable ? $"MOVE {tile.MovementCost}" : "BLOCKED";
        string structure = "";
        if (_match.FindBuildingAt(position) is Building building)
        {
            structure = $"  {building.Name.ToUpperInvariant()} {_match.GetBuildingLevel(building)}";
        }
        return $"{position.Q},{position.R}  {tile.Terrain}  {terrainMovement}{structure}";
    }

    private void DrawWorld(SpriteRenderer sprites)
    {
        foreach (HexTile tile in _match.Map.Tiles)
        {
            (int column, int row) = tile.Position.ToOddR();
            _hex.DrawFill(sprites, tile.Position, TerrainColor(tile.Terrain, column, row));
            if (_reachable.Contains(tile.Position))
            {
                _hex.DrawFill(sprites, tile.Position, Reachable, 0.86f);
            }

            _hex.DrawOutline(sprites, tile.Position, Grid, 2f);
        }

        foreach (HexCoord step in _route)
        {
            _hex.DrawOutline(sprites, step, Ivory, 2.5f);
        }

        DrawTileOutline(sprites, _hover, new Color(231, 225, 209, 180), 2f);
        DrawTileOutline(sprites, _selectedTile, Gold, 3f);

        foreach (Building building in _match.Buildings)
        {
            DrawBuilding(sprites, building);
        }

        foreach (Unit unit in _match.Units)
        {
            DrawUnit(sprites, unit);
        }
    }

    private void DrawBuilding(SpriteRenderer sprites, Building building)
    {
        Color color = building.Kind switch
        {
            BuildingKind.Base => Gold,
            BuildingKind.Tower => new Color(120, 146, 168),
            BuildingKind.Wall => new Color(90, 86, 78),
            BuildingKind.Supply => new Color(92, 122, 86),
            _ => Ivory
        };
        _hex.DrawFill(sprites, building.Position, color, 0.72f);
        int level = _match.GetBuildingLevel(building);
        string mark = building.Kind switch
        {
            BuildingKind.Base => $"B{level}",
            BuildingKind.Tower => $"T{level}",
            BuildingKind.Wall => $"W{level}",
            BuildingKind.Supply => $"S{level}",
            _ => "?"
        };
        Vector2 center = _hex.Center(building.Position);
        BitmapText.Draw(sprites, mark, new Vector2(center.X - 6f, center.Y - 8f), Ivory, 2);
    }

    private void DrawUnit(SpriteRenderer sprites, Unit unit)
    {
        if (!unit.IsAlive || !_match.IsVisibleTo(unit.Id, _match.ActivePlayerIndex))
        {
            return;
        }

        Color color = _colors.TryGetValue(unit.Id, out Color faction) ? faction : Ivory;
        _hex.DrawFill(sprites, unit.Position, color, 0.42f);

        if (_pulseTexture is not null && _pulse?.CurrentSource is Rectangle source)
        {
            Vector2 center = _hex.Center(unit.Position);
            HexPoint top = HexLayout.Corner(HexSize * 0.62f, 5);
            var badge = new Rectangle((int)(center.X + top.X) - 8, (int)(center.Y + top.Y) - 8, 16, 16);
            sprites.Draw(_pulseTexture, badge, source, Color.White);
        }
    }

    private void DrawTileOutline(SpriteRenderer sprites, HexCoord? position, Color color, float thickness)
    {
        if (position is not HexCoord tile)
        {
            return;
        }

        _hex.DrawOutline(sprites, tile, color, thickness);
    }

    private void GetMapBounds(out float minX, out float minY, out float maxX, out float maxY)
    {
        minX = float.PositiveInfinity;
        minY = float.PositiveInfinity;
        maxX = float.NegativeInfinity;
        maxY = float.NegativeInfinity;
        foreach (HexTile tile in _match.Map.Tiles)
        {
            Vector2 center = _hex.Center(tile.Position);
            for (int index = 0; index < 6; index++)
            {
                HexPoint corner = HexLayout.Corner(HexSize, index);
                float x = center.X + corner.X;
                float y = center.Y + corner.Y;
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
        }
    }

    private static Color TerrainColor(TerrainType terrain, int x, int y)
    {
        return terrain switch
        {
            TerrainType.Hill => Hill,
            TerrainType.Forest => Forest,
            TerrainType.Mountain => Mountain,
            TerrainType.Water => Water,
            _ => (x + y) % 2 == 0 ? Plain : PlainAlt
        };
    }

    private static Texture2D CreatePulseTexture(SceneContext context)
    {
        const int frame = 8;
        Color[] shades =
        [
            Color.White,
            new Color(214, 214, 214),
            new Color(150, 150, 150),
            new Color(214, 214, 214)
        ];

        var pixels = new Color[frame * frame * shades.Length];
        for (int index = 0; index < shades.Length; index++)
        {
            Array.Fill(pixels, shades[index], index * frame * frame, frame * frame);
        }

        return context.Resources.CreateTexture("unit-pulse", frame * shades.Length, frame, pixels);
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

    private static string Trim(string value, int max)
    {
        string singleLine = value.Replace('\n', ' ').Replace('\r', ' ');
        return singleLine.Length <= max ? singleLine : singleLine[..max];
    }
}
