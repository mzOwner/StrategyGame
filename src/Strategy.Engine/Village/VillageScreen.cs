namespace Strategy.Engine.Village;

/// <summary>What a village picture shows. It carries no village rules.</summary>
public sealed class VillageScreen
{
    /// <summary>One line across the top of the picture.</summary>
    public string Hud { get; init; } = "";

    /// <summary>Plot the player has chosen, or null when the yard is clear.</summary>
    public string? SelectedId { get; init; }

    /// <summary>Title on the bottom bar.</summary>
    public string BarTitle { get; init; } = "";

    /// <summary>Second line on the bottom bar.</summary>
    public string BarDetail { get; init; } = "";

    /// <summary>True when <see cref="BarDetail"/> is the result of a command.</summary>
    public bool DetailIsNotice { get; init; }

    /// <summary>True when the bottom bar is drawn.</summary>
    public bool ShowBar { get; init; }

    /// <summary>Plots to paint. The picture places each one by <see cref="VillagePlotState.Id"/>.</summary>
    public IReadOnlyList<VillagePlotState> Plots { get; init; } = [];

    /// <summary>Buttons on the bottom bar, from the right edge leftward.</summary>
    public IReadOnlyList<VillageAction> Actions { get; init; } = [];
}

/// <summary>Facts the picture needs in order to draw one plot.</summary>
public sealed class VillagePlotState
{
    /// <summary>Creates the facts for one plot.</summary>
    public VillagePlotState(string id, bool standing, int level, int figures, int guards)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        Standing = standing;
        Level = level;
        Figures = figures;
        Guards = guards;
    }

    /// <summary>Plot id. The picture knows where that id stands.</summary>
    public string Id { get; }

    /// <summary>True when the building is drawn, rather than an empty foundation.</summary>
    public bool Standing { get; }

    /// <summary>Level painted on a standing building.</summary>
    public int Level { get; }

    /// <summary>People drawn at the plot.</summary>
    public int Figures { get; }

    /// <summary>Gold figures drawn at the door.</summary>
    public int Guards { get; }
}

/// <summary>A button the picture can report. The id is opaque to the picture.</summary>
public sealed class VillageAction
{
    /// <summary>Creates a button.</summary>
    public VillageAction(string id, string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        Id = id;
        Label = label;
    }

    /// <summary>Identity reported when the button is pressed.</summary>
    public string Id { get; }

    /// <summary>Text drawn on the button.</summary>
    public string Label { get; }
}

/// <summary>A click the picture understood.</summary>
public readonly record struct VillageInput(VillageInputKind Kind, string Id)
{
    /// <summary>The pointer missed every control.</summary>
    public static VillageInput None { get; } = new(VillageInputKind.None, "");
}

/// <summary>Which kind of control was hit.</summary>
public enum VillageInputKind
{
    /// <summary>The pointer missed the yard and the buttons.</summary>
    None = 0,

    /// <summary>The day control.</summary>
    Day,

    /// <summary>A plot.</summary>
    Select,

    /// <summary>Empty ground, which clears the selection.</summary>
    Clear,

    /// <summary>A button on the bottom bar.</summary>
    Action
}

/// <summary>
/// Supplies the picture and accepts the clicks it reports.
/// The picture does not know what a click changes.
/// </summary>
public interface IVillageBoard
{
    /// <summary>The picture to draw.</summary>
    VillageScreen Screen { get; }

    /// <summary>Accepts one click from the picture.</summary>
    void Apply(VillageInput input);

    /// <summary>True when the board has asked to leave the village picture.</summary>
    bool CampaignRequested { get; }
}
