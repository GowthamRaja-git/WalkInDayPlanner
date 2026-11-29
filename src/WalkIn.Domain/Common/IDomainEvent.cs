namespace WalkIn.Domain.Common;

/// <summary>
/// Observer pattern / domain events: an entity records "something happened"
/// (e.g. a drive was published) without knowing who reacts to it. Handlers that
/// send push notifications or update the search index come in later phases, via
/// the Outbox pattern.
/// </summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}
