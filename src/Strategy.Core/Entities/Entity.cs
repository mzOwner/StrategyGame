namespace Strategy.Core.Entities;

/// <summary>
/// Named object that exists during a match.
/// </summary>
public abstract class Entity
{
    /// <summary>
    /// Creates an entity. The display name is required.
    /// </summary>
    protected Entity(EntityId id, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Id = id;
        Name = name;
    }

    /// <summary>Identity of this object within a match.</summary>
    public EntityId Id { get; }

    /// <summary>Display name from content or from the scenario that created the object.</summary>
    public string Name { get; }
}
