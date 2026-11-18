namespace Strategy.Core.Effects;

/// <summary>Which units receive an effect's payload when it activates.</summary>
public enum TargetScope
{
    /// <summary>Only the unit carrying the effect.</summary>
    Carrier = 0,

    /// <summary>The carrier and other units with the same owner.</summary>
    Allies,

    /// <summary>Units whose owner is not the carrier's owner.</summary>
    Enemies,

    /// <summary>Every unit passed to the resolution.</summary>
    AllUnits
}
