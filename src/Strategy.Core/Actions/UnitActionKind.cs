namespace Strategy.Core.Actions;

/// <summary>Something a unit can spend one action charge to perform.</summary>
public enum UnitActionKind
{
    /// <summary>One movement command, including a coastline transition.</summary>
    Movement,

    /// <summary>One attack command.</summary>
    Attack
}
