using System.Text.Json;
using Strategy.Core.Entities;

namespace Strategy.Ai.Orders;

/// <summary>Reads one order from model text. Extra prose and a markdown fence are ignored.</summary>
public static class ModelOrder
{
    /// <summary>Parses a single order object. Returns false when the text has no order.</summary>
    public static bool TryRead(string? text, out AiOrder order)
    {
        order = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string json = IsolateObject(text);
        OrderBody? body;
        try
        {
            body = JsonSerializer.Deserialize<OrderBody>(json, JsonDefaults);
        }
        catch (JsonException)
        {
            return false;
        }

        if (body?.Kind is null || !Enum.TryParse(body.Kind, ignoreCase: true, out AiOrderKind kind) || !Enum.IsDefined(kind))
        {
            return false;
        }

        EntityId? actor = body.ActorId is int actorId ? new EntityId(actorId) : null;
        EntityId? target = body.TargetId is int targetId ? new EntityId(targetId) : null;
        HexCoord? destination = body.Q is int q && body.R is int r ? new HexCoord(q, r) : null;
        order = new AiOrder(kind, 0, actor, target, destination, body.SkillId);
        return true;
    }

    private static string IsolateObject(string text)
    {
        int start = text.IndexOf('{');
        int end = text.LastIndexOf('}');
        return start >= 0 && end > start ? text[start..(end + 1)] : text;
    }

    private static JsonSerializerOptions JsonDefaults { get; } = new()
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 8
    };

    private sealed class OrderBody
    {
        public string? Kind { get; set; }

        public int? ActorId { get; set; }

        public int? TargetId { get; set; }

        public int? Q { get; set; }

        public int? R { get; set; }

        public string? SkillId { get; set; }
    }
}
