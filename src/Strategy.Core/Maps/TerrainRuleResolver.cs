namespace Strategy.Core.Maps;

/// <summary>
/// Chooses the combat modifier for a unit on one terrain.
/// The numbers come from <see cref="TerrainDefinition"/>. Naval units on water use the naval modifier only.
/// </summary>
public static class TerrainRuleResolver
{
    /// <summary>Modifier for a unit occupying <paramref name="definition"/>.</summary>
    public static TerrainModifier Resolve(TerrainDefinition definition, bool hasNaval)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.Terrain == TerrainType.Mountain)
        {
            return TerrainModifier.None;
        }

        if (definition.Terrain == TerrainType.Water && hasNaval)
        {
            return definition.NavalModifier;
        }

        return definition.OccupiedModifier;
    }
}
