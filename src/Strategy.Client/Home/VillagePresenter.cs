using Strategy.Content;
using Strategy.Content.Catalog;
using Strategy.Core.Entities;
using Strategy.Core.Items;
using Strategy.Core.Units;
using Strategy.Core.Villages;
using Strategy.Engine.Village;

namespace Strategy.Client.Home;

/// <summary>
/// Turns village rules into a picture, and turns a click back into a village command.
/// The picture never calls the village. This is the only place the two meet.
/// </summary>
public sealed class VillagePresenter : IVillageBoard
{
    private readonly VillageHome _home;
    private string? _selected;
    private string _notice = "";

    /// <summary>Binds a home to the village picture.</summary>
    public VillagePresenter(VillageHome home)
    {
        ArgumentNullException.ThrowIfNull(home);
        _home = home;
        if (home.LoadError is not null)
        {
            _notice = home.LoadError;
        }
    }

    /// <inheritdoc />
    public bool CampaignRequested { get; private set; }

    /// <inheritdoc />
    public VillageScreen Screen
    {
        get
        {
            Village? village = _home.Village;
            var actions = new List<VillageAction>();
            if (_selected is not null && village is not null)
            {
                Fill(village, _selected, actions);
            }

            bool showBar = _selected is not null || _notice.Length > 0;
            return new VillageScreen
            {
                Hud = Hud(village),
                SelectedId = _selected,
                BarTitle = Title(_selected),
                BarDetail = Detail(village),
                DetailIsNotice = _notice.Length > 0,
                ShowBar = showBar,
                Plots = Plots(village),
                Actions = actions
            };
        }
    }

    /// <inheritdoc />
    public void Apply(VillageInput input)
    {
        switch (input.Kind)
        {
            case VillageInputKind.Select:
                _selected = input.Id;
                _notice = "";
                break;
            case VillageInputKind.Clear:
                _selected = null;
                break;
            case VillageInputKind.Day:
                if (_home.Village is not null)
                {
                    _notice = _home.Produce();
                }

                break;
            case VillageInputKind.Action:
                Run(input.Id);
                break;
        }
    }

    private void Run(string id)
    {
        if (id == "campaign")
        {
            CampaignRequested = true;
            return;
        }

        string[] parts = id.Split(':');
        if (parts.Length < 2 || _home.Village is not Village village)
        {
            return;
        }

        switch (parts[0])
        {
            case "raise":
                _notice = _home.Raise(parts[1]);
                break;
            case "recruit":
                _notice = _home.Recruit(parts[1]);
                break;
            case "hire":
                _notice = _home.HireGeneral(parts[1]);
                break;
            case "train":
                if (FindGeneral(village, parts[1]) is General general)
                {
                    _notice = _home.Train(general);
                }

                break;
            case "relieve":
                if (FindUnit(village.UnitsAtHome, parts[1]) is Unit unit)
                {
                    _notice = _home.Relieve(unit);
                }

                break;
            case "appoint" when parts.Length == 3:
                if (FindGeneral(village, parts[1]) is General commander && FindUnit(village.UnitsAtHome, parts[2]) is Unit home)
                {
                    _notice = _home.Appoint(commander, home);
                }

                break;
            case "buy":
                _notice = _home.BuyItem(parts[1]);
                break;
            case "equip" when parts.Length == 3 && int.TryParse(parts[1], out int index) && index >= 0 && index < village.Armory.Count:
                if (FindUnit(village.UnitsAtHome, parts[2]) is Unit wearer)
                {
                    _notice = _home.Equip(wearer, village.Armory[index]);
                }

                break;
        }
    }

    private string Hud(Village? village)
    {
        if (village is null)
        {
            return _notice;
        }

        return $"{village.Name}   LV {village.Level}   {village.Experience}/{village.Rules.ExperienceToAdvance(village.Level)}   FOOD {village.GetStock(village.Rules.FoodId)}   DIAMOND {village.GetStock(village.Rules.SpecialId)}   DAY {village.Day}";
    }

    private static string Title(string? id)
    {
        return id switch
        {
            "headquarters" => "HEADQUARTERS",
            "command-hall" => "COMMAND HALL",
            "siege-workshop" => "SIEGE WORKSHOP",
            "market" => "MARKET",
            "barracks" => "BARRACKS",
            "archery" => "ARCHERY",
            "stable" => "STABLE",
            "farm" => "FARM",
            "mine" => "MINE",
            "gate" => "GATE",
            _ => ""
        };
    }

    private string Detail(Village? village)
    {
        if (_notice.Length > 0)
        {
            return _notice;
        }

        if (village is null || _selected is not string id)
        {
            return "";
        }

        if (id == "market")
        {
            return village.Armory.Count == 0 ? "GEAR FOR FOOD" : $"{village.Armory.Count} IN THE ARMORY";
        }

        if (id == "gate")
        {
            return village.HitPoints == 0 ? "THE ROAD OUT" : $"{village.HitPoints} HIT POINTS";
        }

        StructureDefinition? definition = village.Rules.FindStructure(id);
        if (definition is null)
        {
            return "";
        }

        VillageStructure? standing = village.Structures.FirstOrDefault(structure => structure.Id == id);
        if (standing is null)
        {
            return $"{definition.FoodAt(1)} FOOD";
        }

        if (definition.Role == StructureRole.Produce && definition.GoodId is not null)
        {
            string good = definition.GoodId == village.Rules.FoodId ? "FOOD" : "DIAMOND";
            return $"LEVEL {standing.Level}   {definition.YieldAt(standing.Level)} {good} A DAY";
        }

        if (definition.Role == StructureRole.CommandHall && village.Generals.Count > 0)
        {
            General general = village.Generals[0];
            int need = village.Rules.GeneralExperienceToAdvance(general.Level);
            return $"{general.Name}   LV {general.Level}   EXP {general.Experience}/{need}";
        }

        int next = standing.Level + 1;
        string price = next <= definition.MaxLevel ? $"{definition.FoodAt(next)} FOOD" : "HIGHEST";
        return $"LEVEL {standing.Level}   {price}";
    }

    private static List<VillagePlotState> Plots(Village? village)
    {
        string[] ids =
        [
            "command-hall", "headquarters", "mine", "barracks", "farm", "market", "archery", "stable", "gate", "siege-workshop"
        ];
        string guardAt = Standing(village, "command-hall") ? "command-hall" : "headquarters";
        int guards = village?.Generals.Count ?? 0;
        var plots = new List<VillagePlotState>(ids.Length);
        foreach (string id in ids)
        {
            bool market = id == "market";
            int figures = 0;
            if (village is not null && village.Rules.FindStructure(id)?.UnitTypeId is string unitClass)
            {
                figures = village.UnitsAtHome.Count(unit =>
                    string.Equals(village.Rules.ClassOf(unit.UnitTypeId), unitClass, StringComparison.Ordinal));
            }

            plots.Add(new VillagePlotState(
                id,
                market || Standing(village, id),
                market ? 1 : Level(village, id),
                figures,
                id == guardAt ? guards : 0));
        }

        return plots;
    }

    private void Fill(Village village, string id, List<VillageAction> actions)
    {
        if (id == "market")
        {
            actions.Add(new VillageAction("buy:ram", "RAM 320"));
            actions.Add(new VillageAction("buy:bow", "BOW 150"));
            actions.Add(new VillageAction("buy:lance", "LANCE 220"));
            actions.Add(new VillageAction("buy:leather-armor", "ARMOR 90"));
            actions.Add(new VillageAction("buy:short-sword", "SWORD 160"));
            for (int index = 0; index < village.Armory.Count; index++)
            {
                Item item = village.Armory[index];
                foreach (Unit unit in village.UnitsAtHome)
                {
                    actions.Add(new VillageAction($"equip:{index}:{unit.Id.Value}", $"ON {unit.Name}"));
                }
            }

            return;
        }

        if (id == "gate")
        {
            actions.Add(new VillageAction("campaign", "CAMPAIGN"));
        }

        StructureDefinition? definition = village.Rules.FindStructure(id);
        if (definition is null)
        {
            return;
        }

        bool standing = Standing(village, id);
        if (standing && definition.UnitTypeId is string unitClass && _home.Catalog is ContentCatalog catalog)
        {
            int houseLevel = Level(village, id);
            foreach (RecruitOffer offer in village.Rules.Recruits)
            {
                if (!string.Equals(offer.UnitClassId, unitClass, StringComparison.Ordinal) || houseLevel < offer.Level)
                {
                    continue;
                }

                actions.Add(new VillageAction($"recruit:{offer.UnitTypeId}", catalog.GetUnitName(offer.UnitTypeId).ToUpperInvariant()));
            }
        }

        if (standing && definition.Role == StructureRole.CommandHall)
        {
            foreach (General general in village.Generals)
            {
                actions.Add(new VillageAction($"train:{general.Id.Value}", "TRAIN"));
                Unit? command = village.CommandOf(general);
                if (command is null)
                {
                    foreach (Unit unit in village.UnitsAtHome)
                    {
                        if (unit.General is null)
                        {
                            actions.Add(new VillageAction($"appoint:{general.Id.Value}:{unit.Id.Value}", unit.Name));
                        }
                    }
                }
                else if (village.UnitsAtHome.Contains(command))
                {
                    actions.Add(new VillageAction($"relieve:{command.Id.Value}", "RELIEVE"));
                }
            }

            if (village.Rules.Generals.Count > 0)
            {
                actions.Add(new VillageAction($"hire:{village.Rules.Generals[0].Id}", "HIRE"));
            }
        }

        actions.Add(new VillageAction($"raise:{id}", standing ? "RAISE" : "BUILD"));
    }

    private static bool Standing(Village? village, string id)
    {
        return village?.Structures.Any(structure => structure.Id == id) == true;
    }

    private static int Level(Village? village, string id)
    {
        return village?.Structures.FirstOrDefault(structure => structure.Id == id)?.Level ?? 0;
    }

    private static General? FindGeneral(Village village, string id)
    {
        if (!int.TryParse(id, out int value))
        {
            return null;
        }

        var entity = new EntityId(value);
        foreach (General general in village.Generals)
        {
            if (general.Id == entity)
            {
                return general;
            }
        }

        return null;
    }

    private static Unit? FindUnit(IReadOnlyList<Unit> units, string id)
    {
        if (!int.TryParse(id, out int value))
        {
            return null;
        }

        var entity = new EntityId(value);
        foreach (Unit unit in units)
        {
            if (unit.Id == entity)
            {
                return unit;
            }
        }

        return null;
    }
}
