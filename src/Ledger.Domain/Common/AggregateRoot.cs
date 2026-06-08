namespace Ledger.Domain.Common;

/// <summary>
/// Base class for all aggregate roots.
/// Aggregates collect domain events in-memory; the infrastructure layer
/// dispatches them after persistence to keep the write side consistent.
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<DomainEvent> _domainEvents = [];

    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(DomainEvent domainEvent) =>
        _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
