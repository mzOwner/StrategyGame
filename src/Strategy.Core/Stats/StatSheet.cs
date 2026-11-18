using Strategy.Core.Effects;
using Strategy.Core.Maps;
using Strategy.Core.Units;

namespace Strategy.Core.Stats;

/// <summary>
/// Base stats and maximum HP captured when a unit enters a battle.
/// Later evaluations reuse those values and recalculate only the dynamic layers.
/// </summary>
public sealed class StatSheet
{
    private StatSheet(Unit unit, StatVector baseStats, int maximumHp)
    {
        Unit = unit;
        Base = baseStats;
        MaximumHp = maximumHp;
    }

    /// <summary>Unit these battle stats belong to.</summary>
    public Unit Unit { get; }

    /// <summary>Base stats fixed at initialization. Temporary modifiers are not included.</summary>
    public StatVector Base { get; }

    /// <summary>Maximum HP fixed at initialization.</summary>
    public int MaximumHp { get; }

    /// <summary>
    /// Captures base stats and maximum HP, then stores them on the unit.
    /// Current HP keeps any deficit the unit already had. A defeated unit stays defeated.
    /// </summary>
    public static StatSheet Initialize(Unit unit, EffectSystem effects, TerrainType occupied)
    {
        ArgumentNullException.ThrowIfNull(unit);
        if (unit.BattleStats is not null || unit.Stats.HasBattleMaximum)
        {
            throw new InvalidOperationException("Battle stats are already initialized.");
        }

        StatVector baseStats = StatCalculator.CalculateBase(unit);
        int maximumHp = StatCalculator.CalculateMaximumHealth(unit, effects, occupied);
        var sheet = new StatSheet(unit, baseStats, maximumHp);
        unit.Stats.InitializeBattleHealth(maximumHp);
        unit.BindBattleStats(sheet);
        return sheet;
    }

    /// <summary>Effective stats for the current effects and terrain. Base stats and maximum HP stay as captured.</summary>
    public StatBreakdown Evaluate(EffectSystem effects, TerrainModifier terrain, TerrainType? occupied, int positionMorale = 0)
    {
        return StatCalculator.Evaluate(Unit, effects, terrain, occupied, Base, MaximumHp, positionMorale);
    }
}
