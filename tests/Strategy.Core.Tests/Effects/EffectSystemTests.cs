using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Units;

namespace Strategy.Core.Tests.Effects;

public class EffectSystemTests
{
    [Fact]
    public void Mitigation_UsesUpgradeScaling()
    {
        var effects = new EffectSystem();
        var definition = new EffectDefinition(
            "ward",
            "Ward",
            EffectType.Mitigation,
            EffectTrigger.None,
            magnitude: 4,
            durationTurns: 0,
            new EffectScaling(MagnitudePerRank: 2, MaxRank: 3));

        effects.Apply(new EntityId(1), definition, upgradeRank: 2);

        Assert.Equal(8, effects.GetMagnitude(new EntityId(1), EffectType.Mitigation));
    }

    [Fact]
    public void Scaling_ClampsRankAndIgnoresRankWhenUncappedIsZero()
    {
        var capped = new EffectScaling(MagnitudePerRank: 2, MaxRank: 3);
        var unscaled = EffectScaling.None;

        Assert.Equal(10, capped.Resolve(baseMagnitude: 4, rank: 9));
        Assert.Equal(4, unscaled.Resolve(baseMagnitude: 4, rank: 9));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1, -1)]
    public void Scaling_RejectsNegativeInput(int baseMagnitude, int rank)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EffectScaling.None.Resolve(baseMagnitude, rank));
    }

    [Fact]
    public void DamageOverTime_DamagesOnTurnEnd_ThenExpires()
    {
        var effects = new EffectSystem();
        Unit unit = CreateUnit(health: 20);
        effects.Apply(
            unit.Id,
            new EffectDefinition("burn", "Burn", EffectType.DamageOverTime, EffectTrigger.None, 4, durationTurns: 2, EffectScaling.None));

        UnitEffectProcessor.ApplyTurnEnd(unit, effects);
        Assert.Equal(16, unit.Stats.Health);
        Assert.Single(effects.GetEffects(unit.Id));

        UnitEffectProcessor.ApplyTurnEnd(unit, effects);
        Assert.Equal(12, unit.Stats.Health);
        Assert.Empty(effects.GetEffects(unit.Id));

        UnitEffectProcessor.ApplyTurnEnd(unit, effects);
        Assert.Equal(12, unit.Stats.Health);
    }

    [Fact]
    public void Regeneration_HealsOnTurnStart_AndDoesNotRevive()
    {
        var effects = new EffectSystem();
        Unit unit = CreateUnit(health: 20);
        unit.ApplyDamage(10);
        effects.Apply(
            unit.Id,
            new EffectDefinition("mend", "Mend", EffectType.Regeneration, EffectTrigger.None, 6, durationTurns: 0, EffectScaling.None));

        UnitEffectProcessor.ApplyTurnStart(unit, effects);
        Assert.Equal(16, unit.Stats.Health);

        unit.ApplyDamage(16);
        UnitEffectProcessor.ApplyTurnStart(unit, effects);
        Assert.Equal(0, unit.Stats.Health);
        Assert.False(unit.IsAlive);
    }

    [Fact]
    public void Resolve_SpendsOnlyTheListeningEffect()
    {
        var effects = new EffectSystem();
        Unit unit = CreateUnit(health: 20);
        effects.Apply(unit.Id, new EffectDefinition("burn", "Burn", EffectType.DamageOverTime, EffectTrigger.None, 4, 2, EffectScaling.None));
        effects.Apply(unit.Id, new EffectDefinition("mend", "Mend", EffectType.Regeneration, EffectTrigger.None, 6, 2, EffectScaling.None));
        effects.Apply(unit.Id, new EffectDefinition("ward", "Ward", EffectType.Mitigation, EffectTrigger.None, 3, 2, EffectScaling.None));

        effects.Resolve(ActivationTrigger.PlayerTurnEnd, playerIndex: 0, [unit]);

        Assert.Equal(1, Remaining(effects, unit.Id, "burn"));
        Assert.Equal(2, Remaining(effects, unit.Id, "mend"));
        Assert.Equal(2, Remaining(effects, unit.Id, "ward"));

        effects.Resolve(ActivationTrigger.OwnerTurnEnd, playerIndex: 1, [unit]);
        Assert.Equal(2, Remaining(effects, unit.Id, "mend"));

        effects.Resolve(ActivationTrigger.OwnerTurnEnd, playerIndex: 0, [unit]);
        Assert.Equal(1, Remaining(effects, unit.Id, "mend"));
        Assert.Equal(1, Remaining(effects, unit.Id, "burn"));
    }

    [Fact]
    public void Raise_ReturnsOnlyMatchingTriggerEffects()
    {
        var effects = new EffectSystem();
        var id = new EntityId(4);
        effects.Apply(
            id,
            new EffectDefinition("riposte", "Riposte", EffectType.Trigger, EffectTrigger.DamageTaken, 5, 0, EffectScaling.None));
        effects.Apply(
            id,
            new EffectDefinition("ward", "Ward", EffectType.Mitigation, EffectTrigger.None, 9, 0, EffectScaling.None));

        Assert.Equal(5, effects.Raise(id, EffectTrigger.DamageTaken));
        Assert.Equal(0, effects.Raise(id, EffectTrigger.TurnStart));
    }

    private static int Remaining(EffectSystem effects, EntityId id, string effectId)
    {
        return effects.GetEffects(id).Single(effect => effect.Definition.Id == effectId).RemainingTurns;
    }

    private static Unit CreateUnit(int health)
    {
        var unit = new Unit(new EntityId(1), "test", "Test", new UnitStats(health, 1, 0, 1, 1), ownerId: 0);
        return unit;
    }
}
