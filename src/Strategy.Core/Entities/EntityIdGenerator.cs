namespace Strategy.Core.Entities;

/// <summary>
/// Issues entity identities in ascending order, starting at 1.
/// </summary>
public sealed class EntityIdGenerator
{
    private int _next = 1;

    /// <summary>Returns the next unused identity.</summary>
    public EntityId Next()
    {
        int value = _next;
        _next++;
        return new EntityId(value);
    }
}
