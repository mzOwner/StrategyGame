using Strategy.Core.Effects;
using Strategy.Core.Maps;

namespace Strategy.Core.Tests.Support;

/// <summary>The terrain library the combat and movement tests share.</summary>
public static class TestTerrain
{
    /// <summary>Hill, forest, and water rules used when a test needs configured modifiers.</summary>
    public static TerrainLibrary Library()
    {
        var library = new TerrainLibrary();
        library.Set(new TerrainDefinition(TerrainType.Hill, 1, passable: true, outgoingDamage: 5));
        library.Set(new TerrainDefinition(TerrainType.Forest, 1, passable: true, armor: 7));
        library.Set(new TerrainDefinition(
            TerrainType.Water,
            1,
            passable: true,
            statPenaltyPercent: 10,
            navalMorale: 6,
            maxHexDistance: 2,
            navalPassiveId: "naval"));
        return library;
    }

    /// <summary>The passive that marks a unit as naval for <see cref="Library"/>.</summary>
    public static EffectDefinition Naval()
    {
        return new EffectDefinition(
            "naval",
            "Naval",
            EffectType.Passive,
            EffectTrigger.None,
            magnitude: 0,
            durationTurns: 0,
            EffectScaling.None);
    }
}
