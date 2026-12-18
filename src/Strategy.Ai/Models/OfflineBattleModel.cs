using System.Text.Json;
using Strategy.Ai.Orders;
using Strategy.Core.Entities;

namespace Strategy.Ai.Models;

/// <summary>
/// Answers a battle briefing on this machine with <see cref="StaffChoice"/>, the same choice the tactical commander plays.
/// The same briefing always yields the same order. Silence means the staff list was empty and the tactical commander should play.
/// </summary>
public sealed class OfflineBattleModel : IBattleModel
{
    /// <inheritdoc />
    public string Complete(string system, string user)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(system);
        ArgumentException.ThrowIfNullOrWhiteSpace(user);
        Briefing? briefing;
        try
        {
            briefing = JsonSerializer.Deserialize<Briefing>(user, JsonDefaults);
        }
        catch (JsonException)
        {
            return "";
        }

        if (briefing is null)
        {
            return "";
        }

        if (!string.Equals(briefing.Phase, "Action", StringComparison.OrdinalIgnoreCase))
        {
            return JsonSerializer.Serialize(new { kind = "AdvancePhase" });
        }

        List<StaffLine> staff = briefing.Staff ?? [];
        if (staff.Count == 0 || string.IsNullOrWhiteSpace(staff[0].Kind))
        {
            return "";
        }

        return Choose(briefing, staff);
    }

    private static string Choose(Briefing briefing, List<StaffLine> staff)
    {
        var orders = new List<AiOrder>(staff.Count);
        foreach (StaffLine line in staff)
        {
            if (TryLine(line, out AiOrder order))
            {
                orders.Add(order);
            }
        }

        if (orders.Count == 0)
        {
            return "";
        }

        AiOrder chosen = StaffChoice.Pick(orders, tile => TerrainAt(briefing, tile));
        return JsonSerializer.Serialize(new
        {
            kind = chosen.Kind.ToString(),
            actorId = chosen.ActorId?.Value,
            targetId = chosen.TargetId?.Value,
            q = chosen.Destination?.Q,
            r = chosen.Destination?.R,
            skillId = chosen.SkillId
        });
    }

    private static bool TryLine(StaffLine line, out AiOrder order)
    {
        order = default;
        if (line.Kind is null || !Enum.TryParse(line.Kind, ignoreCase: true, out AiOrderKind kind) || !Enum.IsDefined(kind))
        {
            return false;
        }

        EntityId? actor = line.ActorId is int actorId ? new EntityId(actorId) : null;
        EntityId? target = line.TargetId is int targetId ? new EntityId(targetId) : null;
        HexCoord? destination = line.Q is int q && line.R is int r ? new HexCoord(q, r) : null;
        order = new AiOrder(kind, line.Score, actor, target, destination, line.SkillId);
        return true;
    }

    private static string? TerrainAt(Briefing briefing, HexCoord tile)
    {
        foreach (TileLine ground in briefing.Tiles ?? [])
        {
            if (ground.Q == tile.Q && ground.R == tile.R)
            {
                return ground.Terrain;
            }
        }

        return null;
    }

    private static JsonSerializerOptions JsonDefaults { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 16
    };

    private sealed class Briefing
    {
        public string? Phase { get; set; }

        public List<StaffLine>? Staff { get; set; }

        public List<TileLine>? Tiles { get; set; }
    }

    private sealed class StaffLine
    {
        public string? Kind { get; set; }

        public int? ActorId { get; set; }

        public int? TargetId { get; set; }

        public int? Q { get; set; }

        public int? R { get; set; }

        public string? SkillId { get; set; }

        public int Score { get; set; }
    }

    private sealed class TileLine
    {
        public int Q { get; set; }

        public int R { get; set; }

        public string? Terrain { get; set; }
    }
}
