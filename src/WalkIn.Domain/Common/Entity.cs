namespace WalkIn.Domain.Common;

/// <summary>
/// Base class for entities: objects with an identity that lasts over time.
/// Two entities are the same if their Id is the same, even if other fields differ
/// (unlike value objects, which are equal when all their values are equal).
/// </summary>
public abstract class Entity<TId>
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public TId Id { get; protected init; } = default!;

    /// <summary>Events raised since the entity was loaded; dispatched after saving (later phase).</summary>
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
