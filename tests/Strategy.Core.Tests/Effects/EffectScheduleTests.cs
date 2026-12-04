using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Effects;

public class EffectScheduleTests
{
    [Fact]
    public void DifferentTriggers_DoNotShareAClock()
    {
        var effects = new EffectSystem();
        Unit owner = Unit(1, ownerId: 0, health: 40);
        owner.ApplyDamage(14);
        Unit other = Unit(2, ownerId: 1, health: 30);
        effects.Apply(owner.Id, Tick(4, duration: 3));
        effects.Apply(owner.Id, Regen(5, duration: 3));
        effects.Apply(owner.Id, Listening("spark", EffectType.Regeneration, ActivationTrigger.PlayerTurnStart, magnitude: 2, duration: 1));

        Apply(effects, ActivationTrigger.PlayerTurnEnd, player: 0, owner, other);

        Assert.Equal(30, owner.Stats.Health);
        Assert.Equal(30, other.Stats.Health);
        Assert.Equal(2, Remaining(effects, owner.Id, "tick"));
        Assert.Equal(3, Remaining(effects, owner.Id, "mend"));
        Assert.Equal(1, Remaining(effects, owner.Id, "spark"));

        Apply(effects, ActivationTrigger.RoundEnd, player: 0, owner, other);
        Apply(effects, ActivationTrigger.DamageReceived, player: 0, owner, other);
        Assert.Equal(30, owner.Stats.Health);
        Assert.Equal(2, Remaining(effects, owner.Id, "tick"));
        Assert.Equal(3, Remaining(effects, owner.Id, "mend"));
    }

    [Fact]
    public void SameEvent_ActivatesEveryListeningEffect()
    {
        var effects = new EffectSystem();
        Unit unit = Unit(1, ownerId: 0, health: 40);
        unit.ApplyDamage(20);
        effects.Apply(unit.Id, Tick(4, duration: 2, id: "burn-a"));
        effects.Apply(unit.Id, Tick(6, duration: 2, id: "burn-b"));

        Apply(effects, ActivationTrigger.PlayerTurnEnd, player: 0, unit);

        Assert.Equal(30, unit.Stats.Health);
        Assert.Equal(1, Remaining(effects, unit.Id, "burn-a"));
        Assert.Equal(1, Remaining(effects, unit.Id, "burn-b"));
    }

    [Fact]
    public void PlayerTurnHeal_ExpiresAfterItsOwnActivations()
    {
        var effects = new EffectSystem();
        Unit unit = Unit(1, ownerId: 0, health: 30);
        unit.ApplyDamage(20);
        effects.Apply(unit.Id, Tick(4, duration: 3));

        Apply(effects, ActivationTrigger.PlayerTurnEnd, player: 0, unit);
        Apply(effects, ActivationTrigger.PlayerTurnEnd, player: 1, unit);
        Apply(effects, ActivationTrigger.OwnerTurnEnd, player: 0, unit);
        Assert.Equal(18, unit.Stats.Health);
        Assert.Equal(1, Remaining(effects, unit.Id, "tick"));

        Apply(effects, ActivationTrigger.PlayerTurnEnd, player: 0, unit);
        Assert.Equal(22, unit.Stats.Health);
        Assert.Empty(effects.GetEffects(unit.Id));

        Apply(effects, ActivationTrigger.PlayerTurnEnd, player: 1, unit);
        Assert.Equal(22, unit.Stats.Health);
    }

    [Fact]
    public void Regeneration_ExpiresAfterOwnerTurnEndsOnly()
    {
        var effects = new EffectSystem();
        Unit unit = Unit(1, ownerId: 0, health: 20);
        unit.ApplyDamage(15);
        effects.Apply(unit.Id, Regen(4, duration: 3));

        Apply(effects, ActivationTrigger.PlayerTurnEnd, player: 0, unit);
        Apply(effects, ActivationTrigger.OwnerTurnEnd, player: 1, unit);
        Assert.Equal(5, unit.Stats.Health);
        Assert.Equal(3, Remaining(effects, unit.Id, "mend"));

        Apply(effects, ActivationTrigger.OwnerTurnEnd, player: 0, unit);
        Apply(effects, ActivationTrigger.OwnerTurnEnd, player: 0, unit);
        Apply(effects, ActivationTrigger.OwnerTurnEnd, player: 0, unit);
        Assert.Equal(17, unit.Stats.Health);
        Assert.Empty(effects.GetEffects(unit.Id));

        Apply(effects, ActivationTrigger.OwnerTurnEnd, player: 0, unit);
        Assert.Equal(17, unit.Stats.Health);
    }

    [Fact]
    public void ProcessingPriority_ResolvesLowerValuesFirst()
    {
        var effects = new EffectSystem();
        Unit unit = Unit(1, ownerId: 0, health: 30);
        unit.ApplyDamage(22);
        effects.Apply(unit.Id, Payload("late-burn", EffectType.Regeneration, 3, priority: 10));
        effects.Apply(unit.Id, Payload("early-mend", EffectType.Regeneration, 5, priority: 0));

        IReadOnlyList<EffectActivation> activations = effects.Resolve(ActivationTrigger.PlayerTurnEnd, 0, [unit]);
        foreach (EffectActivation activation in activations)
        {
            UnitEffectProcessor.Apply(unit, activation.Type, activation.Magnitude);
        }

        Assert.Equal(["early-mend", "late-burn"], activations.Select(activation => activation.EffectId).ToArray());
        Assert.Equal(16, unit.Stats.Health);
    }

    [Fact]
    public void StackingPolicies_StackRefreshIgnoreAndReplace()
    {
        var effects = new EffectSystem();
        var id = new EntityId(4);
        var stack = Tick(1, duration: 2, id: "stack", stacking: StackingPolicy.Stack);
        effects.Apply(id, stack);
        effects.Apply(id, stack);
        Assert.Equal(2, effects.GetEffects(id).Count);

        var refresh = Tick(1, duration: 2, id: "refresh", stacking: StackingPolicy.Refresh);
        effects.Apply(id, refresh);
        effects.Resolve(ActivationTrigger.PlayerTurnEnd, 0, [Unit(4, ownerId: 0, health: 20)]);
        Assert.Equal(1, Remaining(effects, id, "refresh"));
        effects.Apply(id, refresh);
        Assert.Equal(1, effects.GetEffects(id).Count(effect => effect.Definition.Id == "refresh"));
        Assert.Equal(2, Remaining(effects, id, "refresh"));

        var ignore = Tick(9, duration: 4, id: "ignore", stacking: StackingPolicy.Ignore);
        effects.Apply(id, ignore);
        effects.Apply(id, ignore);
        Assert.Equal(1, effects.GetEffects(id).Count(effect => effect.Definition.Id == "ignore"));
        Assert.Equal(9, effects.GetEffects(id).Single(effect => effect.Definition.Id == "ignore").Magnitude);

        effects.Apply(id, Tick(3, duration: 1, id: "replace", stacking: StackingPolicy.Replace));
        effects.Apply(id, Tick(8, duration: 4, id: "replace", stacking: StackingPolicy.Replace));
        AppliedEffect replaced = effects.GetEffects(id).Single(effect => effect.Definition.Id == "replace");
        Assert.Equal(8, replaced.Magnitude);
        Assert.Equal(4, replaced.RemainingTurns);
    }

    [Fact]
    public void AllUnitsScope_HitsEveryUnitOncePerActivation()
    {
        var effects = new EffectSystem();
        Unit carrier = Unit(1, ownerId: 0, health: 20);
        Unit ally = Unit(2, ownerId: 0, health: 20);
        var spread = new EffectDefinition(
            "wildfire",
            "Wildfire",
            EffectType.Regeneration,
            EffectTrigger.None,
            magnitude: 3,
            durationTurns: 1,
            EffectScaling.None,
            activation: ActivationTrigger.PlayerTurnEnd,
            targetScope: TargetScope.AllUnits);

        carrier.ApplyDamage(6);
        ally.ApplyDamage(6);
        effects.Apply(carrier.Id, spread);
        IReadOnlyList<EffectActivation> activations = effects.Resolve(ActivationTrigger.PlayerTurnEnd, 0, [carrier, ally]);
        foreach (EffectActivation activation in activations)
        {
            Unit target = activation.TargetId == carrier.Id ? carrier : ally;
            UnitEffectProcessor.Apply(target, activation.Type, activation.Magnitude);
        }

        Assert.Equal([carrier.Id, ally.Id], activations.Select(activation => activation.TargetId).ToArray());
        Assert.Equal(17, carrier.Stats.Health);
        Assert.Equal(17, ally.Stats.Health);
        Assert.Empty(effects.GetEffects(carrier.Id));
    }

    private static void Apply(EffectSystem effects, ActivationTrigger trigger, int player, params Unit[] units)
    {
        foreach (EffectActivation activation in effects.Resolve(trigger, player, units))
        {
            Unit target = units.Single(unit => unit.Id == activation.TargetId);
            UnitEffectProcessor.Apply(target, activation.Type, activation.Magnitude);
        }
    }

    private static int Remaining(EffectSystem effects, EntityId id, string effectId)
    {
        return effects.GetEffects(id).Single(effect => effect.Definition.Id == effectId).RemainingTurns;
    }

    private static Unit Unit(int id, int ownerId, int health)
    {
        return new Unit(new EntityId(id), "test", "Test", new UnitStats(health, 1, 0, 1, 1), ownerId);
    }

    private static EffectDefinition Tick(int magnitude, int duration, string id = "tick", StackingPolicy stacking = StackingPolicy.Stack)
    {
        return Payload(id, EffectType.Regeneration, magnitude, duration, ActivationTrigger.PlayerTurnEnd, stacking);
    }

    private static EffectDefinition Regen(int magnitude, int duration)
    {
        return Payload("mend", EffectType.Regeneration, magnitude, duration, ActivationTrigger.OwnerTurnEnd, StackingPolicy.Stack);
    }

    private static EffectDefinition Listening(string id, EffectType type, ActivationTrigger activation, int magnitude, int duration)
    {
        return Payload(id, type, magnitude, duration, activation, StackingPolicy.Stack);
    }

    private static EffectDefinition Payload(
        string id,
        EffectType type,
        int magnitude,
        int duration = 1,
        ActivationTrigger activation = ActivationTrigger.PlayerTurnEnd,
        StackingPolicy stacking = StackingPolicy.Stack,
        int priority = 0)
    {
        return new EffectDefinition(
            id,
            id,
            type,
            EffectTrigger.None,
            magnitude,
            duration,
            EffectScaling.None,
            activation,
            processingPriority: priority,
            stacking: stacking);
    }
}
