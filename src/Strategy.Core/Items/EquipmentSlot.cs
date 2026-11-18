namespace Strategy.Core.Items;

/// <summary>Slot an item occupies on a unit.</summary>
public enum EquipmentSlot
{
    /// <summary>A weapon. Contributes attack.</summary>
    Weapon,

    /// <summary>Armor. Contributes defense.</summary>
    Armor,

    /// <summary>A trinket or banner that does not use the weapon or armor slot.</summary>
    Accessory
}
