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

// Action grants and the normal activation.
public sealed partial class Match
{
    /// <summary>
    /// Completes this unit's normal activation and forfeits charges that cannot survive completion.
    /// A stunned unit is rejected and keeps its charges.
    /// The player's turn, phase, and every other unit stay as they are.
    /// Calling it again is accepted and does not remove surviving bonus charges.
    /// </summary>
    public bool TryFinishActivation(EntityId unitId)
    {
        Unit? unit = FindUnit(unitId);
        if (unit is null || !unit.IsAlive || IsStunned(unit) || IsRouting(unit.Id))
        {
            return false;
        }

        CompleteNormalActivation(unit.Id);
        return true;
    }

    /// <summary>True when this unit can spend a movement charge right now, including a surviving bonus.</summary>
    public bool HasMovementAction(EntityId unitId)
    {
        RequireUnit(unitId);
        return HasUsable(unitId, UnitActionKind.Movement);
    }

    /// <summary>True when this unit can spend an attack charge right now, including a surviving bonus.</summary>
    public bool HasAttackAction(EntityId unitId)
    {
        RequireUnit(unitId);
        return HasUsable(unitId, UnitActionKind.Attack);
    }

    /// <summary>Usable charges of <paramref name="action"/>, after activation and restriction checks.</summary>
    public int GetAvailableActions(EntityId unitId, UnitActionKind action)
    {
        RequireUnit(unitId);
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), action, "Action type is not defined.");
        }

        int total = 0;
        foreach (ActionGrant grant in _grants)
        {
            if (grant.TargetId == unitId && grant.Action == action && IsUsable(grant))
            {
                total += grant.Charges;
            }
        }

        return total;
    }

    /// <summary>Grants still holding charges for this unit, oldest first.</summary>
    public IReadOnlyList<ActionGrant> GetActionGrants(EntityId unitId)
    {
        RequireUnit(unitId);
        var grants = new List<ActionGrant>();
        foreach (ActionGrant grant in _grants)
        {
            if (grant.TargetId == unitId && grant.Charges > 0)
            {
                grants.Add(grant);
            }
        }

        return grants;
    }

    /// <summary>True after this unit has attacked or its owner has finished its normal activation.</summary>
    public bool IsNormalActivationComplete(EntityId unitId)
    {
        RequireUnit(unitId);
        return _normalActivationComplete.Contains(unitId);
    }

    /// <summary>Resource available to pay a skill cost. Units start at zero.</summary>
    public int GetResource(EntityId unitId)
    {
        RequireUnit(unitId);
        return _resource.TryGetValue(unitId, out int amount) ? amount : 0;
    }

    /// <summary>Sets the resource used by skill costs. The value cannot be negative.</summary>
    public void SetResource(EntityId unitId, int amount)
    {
        RequireUnit(unitId);
        if (amount < 0 || amount > RuleLimits.MaxSkillPower)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, $"Resource must be from 0 through {RuleLimits.MaxSkillPower}.");
        }

        _resource[unitId] = amount;
    }

    private void GrantNormalAllowance(Unit unit)
    {
        _grants.RemoveAll(grant => grant.TargetId == unit.Id && grant.Source.Origin == ActionGrantOrigin.NormalAllowance);
        var movement = new ActionGrantSpec(
            UnitActionKind.Movement,
            count: 1,
            survivesNormalCompletion: false,
            ActionExpiration.CurrentOwnerTurnEnd);
        var attack = new ActionGrantSpec(
            UnitActionKind.Attack,
            count: 1,
            survivesNormalCompletion: false,
            ActionExpiration.CurrentOwnerTurnEnd);
        AddGrant(unit.Id, movement, ActionGrantSource.NormalAllowance);
        AddGrant(unit.Id, attack, ActionGrantSource.NormalAllowance);
    }

    /// <summary>
    /// Drops the ordinary move and attack that this owner's units did not spend, and the movement points left with them.
    /// The next window grants a fresh allowance. Nothing unspent is added to it.
    /// </summary>
    private void ConsumeTurnAllowance(int owner)
    {
        _grants.RemoveAll(grant =>
            grant.Source.Origin == ActionGrantOrigin.NormalAllowance
            && FindUnit(grant.TargetId) is Unit unit
            && unit.OwnerId == owner);
        foreach (Unit unit in _units)
        {
            if (unit.OwnerId == owner)
            {
                _movementSpent[unit.Id] = MovementAllowance(unit);
            }
        }
    }

    private ActionGrant AddGrant(EntityId targetId, ActionGrantSpec spec, ActionGrantSource source)
    {
        var grant = new ActionGrant(targetId, spec, source);
        if (_normalActivationComplete.Contains(targetId) && !spec.SurvivesNormalCompletion)
        {
            grant.Forfeit();
            return grant;
        }

        _grants.Add(grant);
        return grant;
    }

    private void RemoveGrants(EntityId unitId)
    {
        _grants.RemoveAll(grant => grant.TargetId == unitId);
        _normalActivationComplete.Remove(unitId);
    }

    private void ExpireGrants(int playerIndex, ActionExpiration expiration)
    {
        _grants.RemoveAll(grant =>
            grant.Expiration == expiration
            && FindUnit(grant.TargetId) is Unit unit
            && unit.OwnerId == playerIndex);
    }

    private bool HasUsable(EntityId unitId, UnitActionKind action)
    {
        foreach (ActionGrant grant in _grants)
        {
            if (grant.TargetId == unitId && grant.Action == action && IsUsable(grant))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsUsable(ActionGrant grant)
    {
        if (grant.Charges <= 0)
        {
            return false;
        }

        if (_normalActivationComplete.Contains(grant.TargetId) && !grant.SurvivesNormalCompletion)
        {
            return false;
        }

        Unit? unit = FindUnit(grant.TargetId);
        if (unit is not null && IsStunned(unit))
        {
            return false;
        }

        if (!grant.Restriction.RequiresActiveOwner)
        {
            return true;
        }

        return unit is not null && SideIsActive(unit.OwnerId);
    }

    private void Consume(EntityId unitId, UnitActionKind action, int count)
    {
        for (int spent = 0; spent < count; spent++)
        {
            ActionGrant? grant = null;
            foreach (ActionGrant candidate in _grants)
            {
                if (candidate.TargetId == unitId && candidate.Action == action && IsUsable(candidate))
                {
                    grant = candidate;
                    break;
                }
            }

            if (grant is null)
            {
                throw new InvalidOperationException($"Unit {unitId} has no usable {action} charge.");
            }

            grant.Consume();
            if (grant.Charges == 0)
            {
                _grants.Remove(grant);
            }
        }
    }

    private void CompleteNormalActivation(EntityId unitId)
    {
        _normalActivationComplete.Add(unitId);
        foreach (ActionGrant grant in _grants)
        {
            if (grant.TargetId == unitId && !grant.SurvivesNormalCompletion)
            {
                grant.Forfeit();
            }
        }

        _grants.RemoveAll(grant => grant.TargetId == unitId && grant.Charges == 0);
    }
}
