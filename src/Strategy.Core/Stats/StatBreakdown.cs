namespace Strategy.Core.Stats;

/// <summary>
/// Separated stat layers for one unit at one moment.
/// A buff is a positive timed modifier. A debuff is a negative timed modifier.
/// Effective stats are the base plus every bonus, clamped at zero. Base stats are not rewritten.
/// <see cref="Bonus"/> is terrain, morale, passives, buffs, and debuffs added together.
/// <paramref name="MoraleScore"/> is the morale total and may pass -3 or 2.
/// The effect rank clamps that total. At -3 or below the unit is stunned. At 2 or above it resists debuffs.
/// The <paramref name="Morale"/> vector is that rank's percentage of base stats, plus modifiers granted directly as morale.
/// </summary>
public readonly record struct StatBreakdown(
    StatVector Base,
    int MaximumHp,
    int CurrentHp,
    StatVector Passive,
    StatVector Terrain,
    StatVector Morale,
    StatVector Buffs,
    StatVector Debuffs,
    int MoraleScore)
{
    /// <summary>
    /// Terrain, morale, passives, buffs, and debuffs as one value per stat.
    /// The layers stay separate in this breakdown. Their sum is what gets added to <see cref="Base"/>.
    /// </summary>
    public StatVector Bonus => Passive + Terrain + Morale + Buffs + Debuffs;

    /// <summary>Base plus <see cref="Bonus"/>. Each stat is at least zero.</summary>
    public StatVector Effective => (Base + Bonus).ClampNonNegative();
}
