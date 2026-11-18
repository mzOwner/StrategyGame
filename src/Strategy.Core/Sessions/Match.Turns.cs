using Strategy.Core.Actions;
using Strategy.Core.Buildings;
using Strategy.Core.Combat;
using Strategy.Core.Effects;
using Strategy.Core.Entities;
using Strategy.Core.Rules;
using Strategy.Core.Skills;
using Strategy.Core.Stats;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Core.Sessions;

// Turn phases and effect triggers.
public sealed partial class Match
{
    /// <summary>
    /// Advances one player phase. Player order stays Start, Action, End, then the next player.
    /// Effects do not run when the match is created, and they do not run while entering Start, Action, or End.
    /// Leaving End raises player-turn end, then the ending owner's turn end, then round end when the last
    /// player finishes. After the clock advances, the next turn and round start events are raised.
    /// Each effect decides which of those events it listens for.
    /// </summary>
    public bool TryAdvancePhase()
    {
        if (_turns.IsComplete)
        {
            return false;
        }

        bool ending = _turns.Phase == TurnPhase.End;
        int endingPlayer = _turns.ActivePlayerIndex;
        int round = _turns.TurnNumber;
        if (ending)
        {
            Raise(ActivationTrigger.PlayerTurnEnd, endingPlayer);
            Raise(ActivationTrigger.OwnerTurnEnd, endingPlayer);
            if (endingPlayer >= Rules.MaxPlayers - 1)
            {
                Raise(ActivationTrigger.RoundEnd, endingPlayer);
            }
        }

        if (!_turns.TryAdvancePhase())
        {
            return false;
        }

        if (ending && !_turns.IsComplete)
        {
            Raise(ActivationTrigger.PlayerTurnStart, _turns.ActivePlayerIndex);
            Raise(ActivationTrigger.OwnerTurnStart, _turns.ActivePlayerIndex);
            if (_turns.TurnNumber != round)
            {
                Raise(ActivationTrigger.RoundStart, _turns.ActivePlayerIndex);
            }
        }

        return true;
    }

    private void Raise(ActivationTrigger trigger, int playerIndex)
    {
        if (trigger == ActivationTrigger.OwnerTurnEnd)
        {
            ExpireGrants(playerIndex, ActionExpiration.CurrentOwnerTurnEnd);
            ClearChargedSkills(playerIndex);
        }

        if (trigger == ActivationTrigger.OwnerTurnStart)
        {
            ExpireGrants(playerIndex, ActionExpiration.NextOwnerTurnStart);
            foreach (Unit unit in _units)
            {
                if (unit.OwnerId == playerIndex)
                {
                    _movementSpent.Remove(unit.Id);
                    _normalActivationComplete.Remove(unit.Id);
                    GrantNormalAllowance(unit);
                }
            }

            DecrementCooldowns(playerIndex);
            foreach (Unit unit in _units)
            {
                if (unit.OwnerId == playerIndex)
                {
                    FillRage(unit);
                }
            }

            MarchHome(playerIndex);
        }

        ApplyTrigger(trigger, playerIndex, _units);
        if (trigger == ActivationTrigger.RoundEnd)
        {
            ExpireAmbush();
        }

        DropBrokenAmbush();
        if (trigger == ActivationTrigger.OwnerTurnEnd)
        {
            FireTowers(playerIndex);
        }

        ReleaseDefeated();
    }

    /// <summary>
    /// Resolves one trigger for the given units only.
    /// Damage and skill events pass the units involved, so a listener on another unit does not spend a duration.
    /// </summary>
    private void ApplyTrigger(ActivationTrigger trigger, int playerIndex, IReadOnlyList<Unit> units)
    {
        foreach (EffectActivation activation in _effects.Resolve(trigger, playerIndex, units))
        {
            Unit? target = FindUnit(activation.TargetId);
            if (target is null)
            {
                continue;
            }

            if (activation.Type == EffectType.DamageOverTime && ResistsDebuffs(target))
            {
                continue;
            }

            UnitEffectProcessor.Apply(target, activation.Type, activation.Magnitude);
        }
    }

    /// <summary>
    /// Drops every defeated unit from its hex and from the battle.
    /// The unit object keeps its final health. The vacated hex can be entered.
    /// </summary>
    private void ReleaseDefeated()
    {
        for (int index = _units.Count - 1; index >= 0; index--)
        {
            Unit unit = _units[index];
            if (unit.IsAlive)
            {
                continue;
            }

            if (Map.Contains(unit.Position) && Map.GetTile(unit.Position).Occupant == unit.Id)
            {
                Map.GetTile(unit.Position).Occupant = null;
            }

            bool leadFallen = _leadByOwner.TryGetValue(unit.OwnerId, out EntityId leadId) && leadId == unit.Id;
            _units.RemoveAt(index);
            _movementSpent.Remove(unit.Id);
            _resource.Remove(unit.Id);
            _rage.Remove(unit.Id);
            _chargedActiveSkills.Remove(unit.Id);
            _ambushRounds.Remove(unit.Id);
            RemoveGrants(unit.Id);
            ClearCooldowns(unit.Id);
            if (leadFallen)
            {
                BeginRout(unit.OwnerId);
            }
        }
    }
}
