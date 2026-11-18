namespace Strategy.Core.Buildings;

/// <summary>
/// The structures a side can place on a battle map.
/// Every building's level is its owner's level.
/// </summary>
public enum BuildingKind
{
    /// <summary>The side's home. One per player. A routed team gathers on the hexes around it.</summary>
    Base,

    /// <summary>
    /// A tower. It holds its hex. At the end of its owner's turn it strikes every enemy within a number of hexes equal to its level.
    /// The shot uses the tower's level as damage and the defender's defense. A unit shot still passes over the tower.
    /// </summary>
    Tower,

    /// <summary>A wall. The owner's units pass through it. An enemy cannot enter it. A shot passes over it.</summary>
    Wall,

    /// <summary>
    /// A supply building. It holds its hex. A shot passes over it.
    /// An enemy attack destroys it and gives each living unit of the attacker one morale step for two rounds.
    /// </summary>
    Supply
}
