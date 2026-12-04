using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Strategy.Engine.Graphics;

namespace Strategy.Engine.Village;

/// <summary>
/// Draws a village and reports which control was clicked.
/// It does not know what a building costs or what a click changes.
/// </summary>
public sealed class VillageView
{
    private const int TextScale = 2;
    private const int Advance = 6 * TextScale;

    private static readonly Color Gold = new(196, 163, 90);
    private static readonly Color Ivory = new(231, 225, 209);
    private static readonly Color Muted = new(168, 164, 150);
    private static readonly Color Notice = new(214, 196, 150);
    private static readonly Color Beyond = new(18, 22, 28);
    private static readonly Color Ground = new(46, 58, 70);
    private static readonly Color GroundAlt = new(40, 51, 62);
    private static readonly Color Dirt = new(112, 86, 62);
    private static readonly Color Field = new(62, 92, 69);
    private static readonly Color Stone = new(108, 112, 120);
    private static readonly Color Wood = new(128, 86, 68);
    private static readonly Color Roof = new(92, 56, 48);
    private static readonly Color Ink = new(24, 18, 14);
    private static readonly Color Panel = new(16, 20, 26, 230);
    private static readonly Color ButtonFill = new(28, 34, 42);

    private static readonly Slot[] Slots =
    [
        new("command-hall", "HALL", SlotKind.House, 36, 16, 220, 175),
        new("headquarters", "HQ", SlotKind.House, 470, 8, 280, 200),
        new("mine", "MINE", SlotKind.Mine, 990, 16, 200, 175),
        new("barracks", "BARRACKS", SlotKind.House, 36, 220, 220, 160),
        new("farm", "FARM", SlotKind.Farm, 280, 230, 200, 170),
        new("market", "MARKET", SlotKind.Market, 790, 236, 180, 155),
        new("archery", "ARCHERY", SlotKind.House, 990, 220, 200, 160),
        new("stable", "STABLE", SlotKind.House, 36, 430, 220, 160),
        new("gate", "GATE", SlotKind.Gate, 500, 420, 220, 175),
        new("siege-workshop", "SIEGE", SlotKind.House, 980, 420, 210, 170)
    ];

    private readonly List<Hit> _hits = [];
    private readonly List<Placed> _placed = [];
    private Rectangle _yard;
    private Rectangle _hud;
    private Rectangle _bar;
    private Rectangle _day;
    private VillageScreen _screen = new();
    private int _viewWidth;
    private int _viewHeight;

    /// <summary>Places the picture for a viewport. Call this before <see cref="Pick"/> or <see cref="Draw"/>.</summary>
    public void Layout(Viewport viewport, VillageScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        _screen = screen;
        _hits.Clear();
        _placed.Clear();
        _viewWidth = viewport.Width;
        _viewHeight = viewport.Height;
        _hud = new Rectangle(16, 12, Math.Max(200, viewport.Width - 32), 56);
        _bar = new Rectangle(16, viewport.Height - 88, Math.Max(200, viewport.Width - 32), 76);
        _yard = new Rectangle(28, 80, Math.Max(200, viewport.Width - 56), Math.Max(200, _bar.Y - 92));
        _day = new Rectangle(_hud.Right - 168, _hud.Y + 10, 152, 36);
        _hits.Add(new Hit(_day, VillageInputKind.Day, ""));

        float sx = _yard.Width / 1232f;
        float sy = _yard.Height / 628f;
        foreach (Slot slot in Slots)
        {
            var bounds = new Rectangle(
                _yard.X + (int)(slot.X * sx),
                _yard.Y + (int)(slot.Y * sy),
                Math.Max(48, (int)(slot.W * sx)),
                Math.Max(48, (int)(slot.H * sy)));
            VillagePlotState state = State(screen, slot.Id);
            _placed.Add(new Placed(slot, state, bounds));
            _hits.Add(new Hit(bounds, VillageInputKind.Select, slot.Id));
        }

        int right = _bar.Right - 16;
        foreach (VillageAction action in screen.Actions)
        {
            int width = (action.Label.Length * Advance) + 20;
            right -= width;
            var bounds = new Rectangle(right, _bar.Y + 28, width, 36);
            right -= 10;
            _hits.Add(new Hit(bounds, VillageInputKind.Action, action.Id));
        }
    }

    /// <summary>The control under a screen point, after <see cref="Layout"/>.</summary>
    public VillageInput Pick(Point point)
    {
        for (int index = _hits.Count - 1; index >= 0; index--)
        {
            if (_hits[index].Bounds.Contains(point))
            {
                Hit hit = _hits[index];
                return new VillageInput(hit.Kind, hit.Id);
            }
        }

        if (_yard.Contains(point))
        {
            return new VillageInput(VillageInputKind.Clear, "");
        }

        return VillageInput.None;
    }

    /// <summary>Draws the picture. The sprite batch must already be open in screen space.</summary>
    public void Draw(SpriteRenderer sprites)
    {
        ArgumentNullException.ThrowIfNull(sprites);
        DrawGround(sprites);
        foreach (Placed placed in _placed)
        {
            DrawPlot(sprites, placed);
        }

        DrawHud(sprites);
        if (_screen.ShowBar)
        {
            DrawBar(sprites);
        }
    }

    private void DrawGround(SpriteRenderer sprites)
    {
        sprites.DrawRectangle(new Rectangle(0, 0, _viewWidth, _viewHeight), Beyond);
        sprites.DrawRectangle(_yard, Ground);
        int patch = 0;
        for (int y = _yard.Y; y < _yard.Bottom; y += 46)
        {
            for (int x = _yard.X; x < _yard.Right; x += 54)
            {
                if ((patch + (x / 54)) % 3 == 0)
                {
                    sprites.DrawRectangle(new Rectangle(x, y, 54, 46), GroundAlt);
                }

                patch++;
            }
        }

        Placed? keep = Find("headquarters");
        if (keep is Placed hall)
        {
            int roadX = hall.Bounds.Center.X - 22;
            int roadTop = hall.Bounds.Bottom + 4;
            sprites.DrawRectangle(new Rectangle(roadX, roadTop, 44, Math.Max(0, _viewHeight - roadTop)), Dirt);
        }

        sprites.DrawRectangle(new Rectangle(_yard.X, _yard.Y, _yard.Width, 10), Stone);
        sprites.DrawRectangle(new Rectangle(_yard.X, _yard.Y, 10, _yard.Height), Stone);
        sprites.DrawRectangle(new Rectangle(_yard.Right - 10, _yard.Y, 10, _yard.Height), Stone);
        Placed? gate = Find("gate");
        if (gate is Placed opening)
        {
            sprites.DrawRectangle(new Rectangle(_yard.X, _yard.Bottom - 10, opening.Bounds.X - _yard.X, 10), Stone);
            sprites.DrawRectangle(new Rectangle(opening.Bounds.Right, _yard.Bottom - 10, _yard.Right - opening.Bounds.Right, 10), Stone);
        }
    }

    private void DrawPlot(SpriteRenderer sprites, Placed placed)
    {
        Rectangle bounds = placed.Bounds;
        Rectangle art = new(bounds.X, bounds.Y, bounds.Width, Math.Max(36, bounds.Height - 22));
        bool standing = placed.State.Standing || placed.Slot.Kind == SlotKind.Market;
        if (!standing && placed.Slot.Kind == SlotKind.Gate)
        {
            int tower = Math.Max(28, art.Width / 5);
            DrawLot(sprites, new Rectangle(art.X, art.Y, tower, art.Height));
            DrawLot(sprites, new Rectangle(art.Right - tower, art.Y, tower, art.Height));
        }
        else if (!standing)
        {
            DrawLot(sprites, art);
        }
        else
        {
            switch (placed.Slot.Kind)
            {
                case SlotKind.Farm:
                    DrawFarm(sprites, art);
                    break;
                case SlotKind.Mine:
                    DrawMine(sprites, art);
                    break;
                case SlotKind.Gate:
                    DrawGate(sprites, art);
                    break;
                case SlotKind.Market:
                    DrawMarket(sprites, art);
                    break;
                default:
                    DrawHouse(sprites, art, HouseWall(placed.Slot.Id), HouseRoof(placed.Slot.Id));
                    break;
            }
        }

        if (_screen.SelectedId == placed.Slot.Id)
        {
            sprites.DrawRectangleOutline(bounds, Gold, 2);
        }

        int labelX = bounds.Center.X - (placed.Slot.Label.Length * Advance / 2);
        BitmapText.Draw(sprites, placed.Slot.Label, new Vector2(labelX, bounds.Bottom - 18), standing ? Ivory : Muted, TextScale);
        if (standing && placed.Slot.Kind != SlotKind.Market && placed.State.Level > 0)
        {
            Color levelColor = placed.Slot.Id == "headquarters" ? Ink : Ivory;
            BitmapText.Draw(sprites, placed.State.Level.ToString(), new Vector2(art.Right - 24, art.Y + 10), levelColor, TextScale);
        }

        int figureX = bounds.X + 16;
        for (int index = 0; index < placed.State.Figures; index++)
        {
            DrawPerson(sprites, new Point(figureX, bounds.Y + 36), Ivory);
            figureX += 18;
        }

        int guardX = bounds.Center.X - 8;
        for (int index = 0; index < placed.State.Guards; index++)
        {
            DrawPerson(sprites, new Point(guardX, bounds.Bottom - 30), Gold);
            guardX += 26;
        }
    }

    private void DrawHud(SpriteRenderer sprites)
    {
        sprites.DrawRectangle(_hud, Panel);
        sprites.DrawRectangleOutline(_hud, Gold, 2);
        BitmapText.Draw(sprites, _screen.Hud, new Vector2(_hud.X + 14, _hud.Y + 18), Ivory, TextScale);
        sprites.DrawRectangle(_day, ButtonFill);
        sprites.DrawRectangleOutline(_day, Gold, 1);
        BitmapText.Draw(sprites, "NEXT DAY", new Vector2(_day.X + 16, _day.Y + 8), Ivory, TextScale);
    }

    private void DrawBar(SpriteRenderer sprites)
    {
        sprites.DrawRectangle(_bar, Panel);
        sprites.DrawRectangleOutline(_bar, Gold, 2);
        BitmapText.Draw(sprites, _screen.BarTitle, new Vector2(_bar.X + 16, _bar.Y + 14), Gold, TextScale);
        BitmapText.Draw(
            sprites,
            _screen.BarDetail,
            new Vector2(_bar.X + 16, _bar.Y + 40),
            _screen.DetailIsNotice ? Notice : Ivory,
            TextScale);
        foreach (Hit hit in _hits)
        {
            if (hit.Kind != VillageInputKind.Action || hit.Bounds.Y < _bar.Y)
            {
                continue;
            }

            sprites.DrawRectangle(hit.Bounds, ButtonFill);
            sprites.DrawRectangleOutline(hit.Bounds, Gold, 1);
            VillageAction? action = _screen.Actions.FirstOrDefault(candidate => candidate.Id == hit.Id);
            if (action is not null)
            {
                BitmapText.Draw(sprites, action.Label, new Vector2(hit.Bounds.X + 10, hit.Bounds.Y + 8), Ivory, TextScale);
            }
        }
    }

    private static void DrawLot(SpriteRenderer sprites, Rectangle art)
    {
        sprites.DrawRectangle(art, new Color(54, 58, 66));
        sprites.DrawRectangleOutline(art, new Color(96, 90, 76), 2);
        sprites.DrawRectangle(new Rectangle(art.X, art.Y, 8, 8), Stone);
        sprites.DrawRectangle(new Rectangle(art.Right - 8, art.Y, 8, 8), Stone);
        sprites.DrawRectangle(new Rectangle(art.X, art.Bottom - 8, 8, 8), Stone);
        sprites.DrawRectangle(new Rectangle(art.Right - 8, art.Bottom - 8, 8, 8), Stone);
    }

    private static void DrawHouse(SpriteRenderer sprites, Rectangle bounds, Color wall, Color roof)
    {
        var walls = new Rectangle(bounds.X + 10, bounds.Y + (bounds.Height / 3), bounds.Width - 20, bounds.Height - (bounds.Height / 3) - 6);
        var cap = new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width - 8, bounds.Height / 3);
        sprites.DrawRectangle(walls, wall);
        sprites.DrawRectangle(cap, roof);
        sprites.DrawRectangle(new Rectangle(walls.Center.X - 9, walls.Bottom - 28, 18, 28), Ink);
    }

    private static void DrawFarm(SpriteRenderer sprites, Rectangle bounds)
    {
        var field = new Rectangle(bounds.X + 6, bounds.Y + 8, (bounds.Width * 3 / 5) - 8, bounds.Height - 16);
        sprites.DrawRectangle(field, Field);
        for (int row = field.Y + 8; row < field.Bottom - 4; row += 12)
        {
            sprites.DrawRectangle(new Rectangle(field.X + 6, row, field.Width - 12, 4), new Color(42, 68, 48));
        }

        var barn = new Rectangle(field.Right + 4, bounds.Y, bounds.Right - field.Right - 8, bounds.Height);
        DrawHouse(sprites, barn, Wood, Roof);
    }

    private static void DrawMine(SpriteRenderer sprites, Rectangle bounds)
    {
        for (int step = 0; step < 4; step++)
        {
            int grow = step * 16;
            sprites.DrawRectangle(
                new Rectangle(bounds.X + 36 - grow, bounds.Y + 8 + (step * (bounds.Height / 5)), bounds.Width - 72 + (grow * 2), bounds.Height / 5),
                Stone);
        }

        sprites.DrawRectangle(new Rectangle(bounds.Center.X - 16, bounds.Y + (bounds.Height / 3), 32, bounds.Height / 3), Ink);
    }

    private static void DrawGate(SpriteRenderer sprites, Rectangle bounds)
    {
        int tower = Math.Max(28, bounds.Width / 5);
        sprites.DrawRectangle(new Rectangle(bounds.X + 6, bounds.Y + 8, tower, bounds.Height - 12), Stone);
        sprites.DrawRectangle(new Rectangle(bounds.Right - 6 - tower, bounds.Y + 8, tower, bounds.Height - 12), Stone);
        sprites.DrawRectangle(new Rectangle(bounds.X + 6, bounds.Y + 8, bounds.Width - 12, 16), Stone);
        sprites.DrawRectangle(new Rectangle(bounds.Center.X - 5, bounds.Y, 10, 24), Gold);
    }

    private static void DrawMarket(SpriteRenderer sprites, Rectangle bounds)
    {
        var stall = new Rectangle(bounds.X + bounds.Width / 5, bounds.Y + bounds.Height / 3, bounds.Width * 3 / 5, bounds.Height / 3);
        sprites.DrawRectangle(stall, Wood);
        int stripe = Math.Max(8, stall.Width / 6);
        for (int x = stall.X; x < stall.Right; x += stripe)
        {
            Color band = ((x / stripe) % 2) == 0 ? Gold : Roof;
            sprites.DrawRectangle(new Rectangle(x, bounds.Y + 12, Math.Min(stripe, stall.Right - x), stall.Y - bounds.Y - 8), band);
        }
    }

    private static void DrawPerson(SpriteRenderer sprites, Point feet, Color cloak)
    {
        sprites.DrawRectangle(new Rectangle(feet.X - 6, feet.Y - 36, 12, 12), new Color(214, 186, 140));
        sprites.DrawRectangle(new Rectangle(feet.X - 9, feet.Y - 24, 18, 24), cloak);
    }

    private VillagePlotState State(VillageScreen screen, string id)
    {
        foreach (VillagePlotState plot in screen.Plots)
        {
            if (plot.Id == id)
            {
                return plot;
            }
        }

        return new VillagePlotState(id, false, 0, 0, 0);
    }

    private Placed? Find(string id)
    {
        foreach (Placed placed in _placed)
        {
            if (placed.Slot.Id == id)
            {
                return placed;
            }
        }

        return null;
    }

    private static Color HouseWall(string id)
    {
        return id switch
        {
            "headquarters" => new Color(86, 78, 64),
            "command-hall" => new Color(70, 84, 104),
            "barracks" => new Color(112, 72, 58),
            "stable" => new Color(120, 96, 64),
            "archery" => new Color(74, 96, 72),
            "siege-workshop" => new Color(72, 70, 74),
            _ => Wood
        };
    }

    private static Color HouseRoof(string id)
    {
        return id == "headquarters" ? Gold : Roof;
    }

    private enum SlotKind
    {
        House,
        Farm,
        Mine,
        Gate,
        Market
    }

    private readonly record struct Slot(string Id, string Label, SlotKind Kind, int X, int Y, int W, int H);

    private readonly record struct Placed(Slot Slot, VillagePlotState State, Rectangle Bounds);

    private readonly record struct Hit(Rectangle Bounds, VillageInputKind Kind, string Id);
}
