using System.Text.Json;
using Strategy.Ai.Models;
using Strategy.Ai.Orders;
using Strategy.Core.Entities;
using Strategy.Core.Sessions;
using Strategy.Core.Turns;
using Strategy.Core.Units;

namespace Strategy.Ai.Command;

/// <summary>
/// Asks a commander model for the next order and falls back to <see cref="TacticalCommander"/> when the model
/// is silent, illegal, or names a unit the owner does not control.
/// The match still applies the order.
/// </summary>
public sealed class ModelCommander : ISideCommander
{
    private readonly IBattleModel _model;
    private readonly TacticalCommander _fallback = new();

    /// <summary>Creates a commander that proposes orders through <paramref name="model"/>.</summary>
    public ModelCommander(IBattleModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
    }

    /// <inheritdoc />
    public AiOrder Choose(Match match, int ownerId)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (TryPropose(match, ownerId, out AiOrder order))
        {
            return order;
        }

        return _fallback.Choose(match, ownerId);
    }

    /// <inheritdoc />
    public bool TryStep(Match match, int ownerId)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (match.IsComplete || !match.SideIsActive(ownerId))
        {
            return false;
        }

        return TryApply(match, ownerId, Choose(match, ownerId));
    }

    /// <inheritdoc />
    public bool TryApply(Match match, int ownerId, AiOrder order)
    {
        ArgumentNullException.ThrowIfNull(match);
        if (ownerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerId), ownerId, "Owner id cannot be negative.");
        }

        if (match.IsComplete || !match.SideIsActive(ownerId))
        {
            return false;
        }

        if (OrderExecutor.Execute(match, order))
        {
            return true;
        }

        return _fallback.TryStep(match, ownerId);
    }

    private bool TryPropose(Match match, int ownerId, out AiOrder order)
    {
        order = default;
        if (!match.SideIsActive(ownerId))
        {
            return false;
        }

        string text;
        try
        {
            text = _model.Complete(BattleBriefing.SystemPrompt, BattleBriefing.Write(match, ownerId));
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or InvalidOperationException or TimeoutException or TaskCanceledException)
        {
            return false;
        }

        if (!ModelOrder.TryRead(text, out order) || !Allowed(match, ownerId, order))
        {
            return false;
        }

        return true;
    }

    private static bool Allowed(Match match, int ownerId, AiOrder order)
    {
        if (match.Phase != TurnPhase.Action)
        {
            return order.Kind == AiOrderKind.AdvancePhase;
        }

        if (order.Kind == AiOrderKind.AdvancePhase)
        {
            return true;
        }

        if (order.ActorId is not EntityId actorId || match.FindUnit(actorId) is not Unit actor || actor.OwnerId != ownerId)
        {
            return false;
        }

        return order.Kind switch
        {
            AiOrderKind.Move => order.Destination is not null,
            AiOrderKind.Attack or AiOrderKind.DestroyBuilding => order.TargetId is not null,
            AiOrderKind.UseSkill => order.TargetId is not null && !string.IsNullOrWhiteSpace(order.SkillId),
            AiOrderKind.Ambush or AiOrderKind.Finish => true,
            _ => false
        };
    }
}
