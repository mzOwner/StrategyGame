using Strategy.Content.Catalog;
using Strategy.Core.Effects;
using Strategy.Core.Stats;

namespace Strategy.Content.Effects;

internal static class EffectReader
{
    internal static EffectDefinition ToEffect(EffectRecord record, string path)
    {
        EffectType? type = record.Type ?? record.Kind;
        if (type is null)
        {
            throw new InvalidDataException($"Effect kind is missing in '{path}'.");
        }

        try
        {
            StatModifier? statModifier = null;
            if (record.Stat is not null || record.StatAmount is not null)
            {
                if (record.Stat is null || record.StatAmount is null)
                {
                    throw new InvalidDataException($"Effect '{record.Id}' in '{path}' must set both stat and statAmount.");
                }

                statModifier = new StatModifier(record.Stat.Value, record.StatAmount.Value)
                {
                    Layer = record.Layer ?? ModifierLayer.Unspecified,
                    RequiresTerrain = record.RequiresTerrain
                };
            }

            return new EffectDefinition(
                ContentIndex.RequireText(record.Id, "effect id", path),
                ContentIndex.RequireText(record.Name, "effect name", path),
                type.Value,
                record.Trigger,
                record.Magnitude,
                record.DurationTurns,
                new EffectScaling(record.MagnitudePerRank, record.MaxRank),
                record.ActivationTrigger,
                record.TargetScope ?? TargetScope.Carrier,
                record.ProcessingPriority ?? 0,
                record.Stacking ?? StackingPolicy.Stack,
                statModifier,
                record.MoraleBonus);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"Invalid effect '{record.Id}' in '{path}'.", exception);
        }
    }
}
