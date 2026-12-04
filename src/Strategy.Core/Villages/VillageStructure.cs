namespace Strategy.Core.Villages;

/// <summary>One structure standing in a village, at the level that village has paid for.</summary>
public sealed class VillageStructure
{
    internal VillageStructure(StructureDefinition definition, int level)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (level < 1 || level > definition.MaxLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, $"Structure level must be from 1 through {definition.MaxLevel}.");
        }

        Definition = definition;
        Level = level;
    }

    /// <summary>The authored structure.</summary>
    public StructureDefinition Definition { get; }

    /// <summary>Content id of <see cref="Definition"/>.</summary>
    public string Id => Definition.Id;

    /// <summary>Levels paid for. Production and roster room both use this.</summary>
    public int Level { get; internal set; }
}
