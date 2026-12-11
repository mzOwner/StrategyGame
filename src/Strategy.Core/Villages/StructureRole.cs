namespace Strategy.Core.Villages;

/// <summary>The one job a village structure performs.</summary>
public enum StructureRole
{
    /// <summary>Adds a stock each day. The farm produces food and the mine produces diamond.</summary>
    Produce,

    /// <summary>Recruits one unit class. Its level is how many units of that class the village can keep.</summary>
    Recruit,

    /// <summary>Caps every other building. No other building can be raised above the headquarters level.</summary>
    Headquarters,

    /// <summary>Handles generals. Its level is how many generals the village can keep.</summary>
    CommandHall,

    /// <summary>Hit points of the village. Its level is how many hit points the gate has.</summary>
    Gate
}
