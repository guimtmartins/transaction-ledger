namespace Ledger.Domain.Common;

/// <summary>
/// Immutable record representing something that happened in the domain.
/// Events are the source of truth in event sourcing — they are never deleted or updated.
/// </summary>
public abstract record DomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
}
