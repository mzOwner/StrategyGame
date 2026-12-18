namespace Strategy.Core.Villages;

/// <summary>Why a village command was refused. <see cref="None"/> means the command was accepted.</summary>
public enum VillageRefusal
{
    /// <summary>The command was accepted.</summary>
    None = 0,

    /// <summary>The unit, general, or item does not belong to this village.</summary>
    NotOwned,

    /// <summary>The unit belongs to another player.</summary>
    WrongOwner,

    /// <summary>The stockpile cannot pay the price.</summary>
    CannotAfford,

    /// <summary>The general has not earned enough experience for the next level.</summary>
    NeedExperience,

    /// <summary>The roster is already at its cap. Units away on campaign still count.</summary>
    RosterFull,

    /// <summary>The headquarters has no free population. A recruited unit requires population.</summary>
    NeedPopulation,

    /// <summary>The village already has as many generals as its cap allows.</summary>
    GeneralCap,

    /// <summary>No rule offers that unit, general, stock, item, or structure.</summary>
    Unknown,

    /// <summary>That unit is already at home or away, or the order lists it twice.</summary>
    AlreadyPresent,

    /// <summary>A defeated unit cannot be recruited or marched.</summary>
    Defeated,

    /// <summary>The general already commands a unit, or the unit already has a general.</summary>
    AlreadyAppointed,

    /// <summary>The general already knows that skill.</summary>
    AlreadyKnown,

    /// <summary>The unit has no general to relieve.</summary>
    NotAppointed,

    /// <summary>The unit is away on campaign. The command needs it at home.</summary>
    Away,

    /// <summary>The unit is at home. Coming back requires a unit that marched.</summary>
    NotAway,

    /// <summary>The structure is already at the highest level its rules allow.</summary>
    MaxLevel,

    /// <summary>The next building level would pass the user's level.</summary>
    LevelCap,

    /// <summary>The next building level would pass the headquarters. The headquarters has to be raised first.</summary>
    HeadquartersCap,

    /// <summary>The headquarters can rise only when every other building is standing at the headquarters level.</summary>
    HeadquartersWaiting,

    /// <summary>The upgrade needs more construction points than the user has left.</summary>
    NeedConstruction,

    /// <summary>Battle stats are fixed, so the unit cannot change its general or enter another battle.</summary>
    BattleLocked,

    /// <summary>A march needs at least one unit.</summary>
    EmptyMarch,

    /// <summary>The order lists the same unit more than once.</summary>
    Duplicate,

    /// <summary>The unit already has an item in that slot.</summary>
    SlotTaken,

    /// <summary>
    /// The structure that does this is not standing.
    /// Infantry needs a barracks, cavalry a stable, archers archery, and siege weapons a siege workshop.
    /// Generals need the command hall.
    /// </summary>
    NeedStructure,

    /// <summary>The recruiting house is standing, and it is below the level this unit type requires.</summary>
    NeedLevel,

    /// <summary>The unit's rank is not the rank this type starts at.</summary>
    WrongRank
}
