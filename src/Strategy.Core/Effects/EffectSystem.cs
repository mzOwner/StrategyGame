using Strategy.Core.Entities;
using Strategy.Core.Rules;
using Strategy.Core.Units;

namespace Strategy.Core.Effects;

/// <summary>
/// Stores effects and resolves the events they individually listen for.
/// Nothing here advances every effect on a shared clock. Duration is spent only by an effect's own activation.
/// Ordering is processing priority, then unit order, then application order. No randomness is used.
/// </summary>
public sealed class EffectSystem
{
    private readonly Dictionary<EntityId, List<AppliedEffect>> _effects = [];

    /// <summary>
    /// Attaches an effect to <paramref name="target"/> according to its stacking policy.
    /// Permanent and timed effects both remain until they expire or <see cref="Remove"/> is called.
    /// </summary>
    public AppliedEffect Apply(EntityId target, EffectDefinition definition, int upgradeRank = 0)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (!_effects.TryGetValue(target, out List<AppliedEffect>? list))
        {
            list = [];
            _effects[target] = list;
        }

        switch (definition.Stacking)
        {
            case StackingPolicy.Ignore:
            {
                AppliedEffect? existing = list.Find(effect => effect.Definition.Id == definition.Id && !effect.IsExpired);
                if (existing is not null)
                {
                    return existing;
                }

                break;
            }
            case StackingPolicy.Refresh:
            {
                AppliedEffect? existing = list.Find(effect => effect.Definition.Id == definition.Id);
                if (existing is not null)
                {
                    existing.Refresh();
                    return existing;
                }

                break;
            }
            case StackingPolicy.Replace:
                list.RemoveAll(effect => effect.Definition.Id == definition.Id);
                break;
            case StackingPolicy.Stack:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(definition), definition.Stacking, "Stacking policy is not defined.");
        }

        var applied = new AppliedEffect(definition, upgradeRank);
        list.Add(applied);
        return applied;
    }

    /// <summary>Removes effects with the given content id. Returns how many were removed.</summary>
    public int Remove(EntityId target, string effectId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(effectId);
        if (!_effects.TryGetValue(target, out List<AppliedEffect>? list))
        {
            return 0;
        }

        int removed = list.RemoveAll(effect => effect.Definition.Id == effectId);
        if (list.Count == 0)
        {
            _effects.Remove(target);
        }

        return removed;
    }

    /// <summary>Active effects on the target, in application order.</summary>
    public IReadOnlyList<AppliedEffect> GetEffects(EntityId target)
    {
        if (!_effects.TryGetValue(target, out List<AppliedEffect>? list))
        {
            return [];
        }

        return list.Where(effect => !effect.IsExpired).ToArray();
    }

    /// <summary>Sum of scaled magnitudes for active effects of <paramref name="type"/>.</summary>
    public int GetMagnitude(EntityId target, EffectType type)
    {
        if (!_effects.TryGetValue(target, out List<AppliedEffect>? list))
        {
            return 0;
        }

        int total = 0;
        foreach (AppliedEffect effect in list)
        {
            if (!effect.IsExpired && effect.Definition.Type == type)
            {
                total = RuleLimits.SaturatingAdd(total, effect.Magnitude);
            }
        }

        return total;
    }

    /// <summary>
    /// Sum of trigger-effect magnitudes listening for <paramref name="trigger"/>.
    /// Other types are ignored, so a mitigation effect does not also fire as a trigger.
    /// </summary>
    public int Raise(EntityId target, EffectTrigger trigger)
    {
        ActivationTrigger activation = EffectDefinition.DefaultActivation(EffectType.Trigger, trigger);
        if (activation == ActivationTrigger.None || !_effects.TryGetValue(target, out List<AppliedEffect>? list))
        {
            return 0;
        }

        int total = 0;
        foreach (AppliedEffect effect in list)
        {
            if (effect.IsExpired)
            {
                continue;
            }

            if (effect.Definition.Type == EffectType.Trigger && effect.Definition.Activation == activation)
            {
                total = RuleLimits.SaturatingAdd(total, effect.Magnitude);
            }
        }

        return total;
    }

    /// <summary>
    /// Activates every effect listening for <paramref name="trigger"/>.
    /// Owner triggers match only units whose owner is <paramref name="playerIndex"/>.
    /// Each matching effect spends one activation after its payload is recorded, then expired effects are removed.
    /// <paramref name="sameSide"/> decides which units share a side. Null treats the same owner as the same side.
    /// </summary>
    public IReadOnlyList<EffectActivation> Resolve(
        ActivationTrigger trigger,
        int playerIndex,
        IReadOnlyList<Unit> units,
        Func<int, int, bool>? sameSide = null)
    {
        ArgumentNullException.ThrowIfNull(units);
        if (!Enum.IsDefined(trigger))
        {
            throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "Activation trigger is not defined.");
        }

        if (trigger == ActivationTrigger.None)
        {
            return [];
        }

        var matched = new List<MatchedEffect>();
        for (int unitIndex = 0; unitIndex < units.Count; unitIndex++)
        {
            Unit unit = units[unitIndex];
            if (!_effects.TryGetValue(unit.Id, out List<AppliedEffect>? list))
            {
                continue;
            }

            for (int effectIndex = 0; effectIndex < list.Count; effectIndex++)
            {
                AppliedEffect effect = list[effectIndex];
                if (Listens(effect, trigger, unit, playerIndex))
                {
                    matched.Add(new MatchedEffect(effect, unit, unitIndex, effectIndex));
                }
            }
        }

        matched.Sort(static (left, right) =>
        {
            int priority = left.Effect.Definition.ProcessingPriority.CompareTo(right.Effect.Definition.ProcessingPriority);
            if (priority != 0)
            {
                return priority;
            }

            int carrier = left.CarrierOrder.CompareTo(right.CarrierOrder);
            return carrier != 0 ? carrier : left.EffectOrder.CompareTo(right.EffectOrder);
        });

        var activations = new List<EffectActivation>();
        foreach (MatchedEffect match in matched)
        {
            foreach (Unit target in Targets(match.Carrier, match.Effect.Definition.TargetScope, units, sameSide))
            {
                activations.Add(new EffectActivation(
                    match.Carrier.Id,
                    target.Id,
                    match.Effect.Definition.Id,
                    match.Effect.Definition.Type,
                    match.Effect.Magnitude,
                    match.Effect.Definition.ProcessingPriority));
            }

            match.Effect.TickDown();
        }

        foreach (Unit unit in units)
        {
            RemoveExpired(unit.Id);
        }

        return activations;
    }

    /// <summary>Removes effects whose activation count has reached zero. Returns how many were removed.</summary>
    public int RemoveExpired(EntityId target)
    {
        if (!_effects.TryGetValue(target, out List<AppliedEffect>? list))
        {
            return 0;
        }

        int removed = list.RemoveAll(effect => effect.IsExpired);
        if (list.Count == 0)
        {
            _effects.Remove(target);
        }

        return removed;
    }

    /// <summary>
    /// Direct regeneration query used by callers that apply healing immediately.
    /// Durations do not change. Match scheduling uses <see cref="Resolve"/> instead.
    /// </summary>
    public EffectTick OnTurnStart(EntityId target)
    {
        return new EffectTick(GetMagnitude(target, EffectType.Regeneration), 0);
    }

    /// <summary>
    /// Resolves player-turn-end effects on one entity and spends only those activations.
    /// </summary>
    public EffectTick OnTurnEnd(EntityId target)
    {
        if (!_effects.TryGetValue(target, out List<AppliedEffect>? list))
        {
            return default;
        }

        var matching = new List<AppliedEffect>();
        foreach (AppliedEffect effect in list)
        {
            if (!effect.IsExpired && effect.Definition.Activation == ActivationTrigger.PlayerTurnEnd)
            {
                matching.Add(effect);
            }
        }

        matching.Sort((left, right) =>
        {
            int priority = left.Definition.ProcessingPriority.CompareTo(right.Definition.ProcessingPriority);
            return priority != 0 ? priority : list.IndexOf(left).CompareTo(list.IndexOf(right));
        });

        foreach (AppliedEffect effect in matching)
        {
            effect.TickDown();
        }

        RemoveExpired(target);
        return default;
    }

    private static bool Listens(AppliedEffect effect, ActivationTrigger trigger, Unit unit, int playerIndex)
    {
        if (effect.IsExpired || effect.Definition.Activation != trigger)
        {
            return false;
        }

        if (trigger is ActivationTrigger.OwnerTurnStart or ActivationTrigger.OwnerTurnEnd)
        {
            return unit.OwnerId == playerIndex;
        }

        return true;
    }

    private static IEnumerable<Unit> Targets(
        Unit carrier,
        TargetScope scope,
        IReadOnlyList<Unit> units,
        Func<int, int, bool>? sameSide)
    {
        switch (scope)
        {
            case TargetScope.Carrier:
                yield return carrier;
                break;
            case TargetScope.Allies:
                foreach (Unit unit in units)
                {
                    if (SharesSide(carrier, unit, sameSide))
                    {
                        yield return unit;
                    }
                }

                break;
            case TargetScope.Enemies:
                foreach (Unit unit in units)
                {
                    if (!SharesSide(carrier, unit, sameSide))
                    {
                        yield return unit;
                    }
                }

                break;
            case TargetScope.AllUnits:
                foreach (Unit unit in units)
                {
                    yield return unit;
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scope), scope, "Target scope is not defined.");
        }
    }

    private static bool SharesSide(Unit carrier, Unit unit, Func<int, int, bool>? sameSide)
    {
        return sameSide is null
            ? unit.OwnerId == carrier.OwnerId
            : sameSide(carrier.OwnerId, unit.OwnerId);
    }

    private readonly record struct MatchedEffect(AppliedEffect Effect, Unit Carrier, int CarrierOrder, int EffectOrder);
}
