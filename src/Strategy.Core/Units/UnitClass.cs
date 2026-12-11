namespace Strategy.Core.Units;

/// <summary>
/// The arm a unit belongs to. A village building recruits one class, and every type in that class shares its room.
/// </summary>
public enum UnitClass
{
    /// <summary>Foot soldiers from the barracks.</summary>
    Infantry,

    /// <summary>Ranged soldiers from archery.</summary>
    Archer,

    /// <summary>Mounted soldiers from the stable.</summary>
    Cavalry,

    /// <summary>Engines from the siege workshop.</summary>
    Siege
}

/// <summary>Content ids for <see cref="UnitClass"/>. Buildings recruit by these ids.</summary>
public static class UnitClassIds
{
    /// <summary>Barracks.</summary>
    public const string Infantry = "infantry";

    /// <summary>Archery.</summary>
    public const string Archer = "archer";

    /// <summary>Stable.</summary>
    public const string Cavalry = "cavalry";

    /// <summary>Siege workshop.</summary>
    public const string Siege = "siege";

    /// <summary>The id a recruiting building uses for <paramref name="unitClass"/>.</summary>
    public static string Of(UnitClass unitClass)
    {
        return unitClass switch
        {
            UnitClass.Infantry => Infantry,
            UnitClass.Archer => Archer,
            UnitClass.Cavalry => Cavalry,
            UnitClass.Siege => Siege,
            _ => throw new ArgumentOutOfRangeException(nameof(unitClass), unitClass, "Unit class is not defined.")
        };
    }
}
