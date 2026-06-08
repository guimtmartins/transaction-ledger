using System.Text.Json;
using Ledger.Application.Common.Interfaces;
using Ledger.Domain.Common;
using Ledger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.EventStore;

/// <summary>
/// Concrete implementation of <see cref="IEventStoreRepository"/>.
/// Writes domain events to the immutable PostgreSQL event store using jsonb columns.
///
/// The event store is append-only:
/// - No UPDATE or DELETE operations are ever issued on stored_events.
/// - Optimistic concurrency is enforced by the unique (StreamId, Version) index.
/// </summary>
public sealed class EventStoreRepository(LedgerDbContext dbContext) : IEventStoreRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task AppendEventsAsync(
        Guid streamId,
        IEnumerable<DomainEvent> events,
        string initiatedByUserId,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var currentVersion = await GetCurrentVersionAsync(streamId, cancellationToken);

        foreach (var domainEvent in events)
        {
            currentVersion++;

            var storedEvent = StoredEvent.Create(
                streamId: streamId,
                eventType: domainEvent.GetType().AssemblyQualifiedName
                    ?? domainEvent.GetType().FullName
                    ?? domainEvent.GetType().Name,
                eventData: JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), JsonOptions),
                version: currentVersion,
                initiatedByUserId: initiatedByUserId,
                correlationId: correlationId);

            await dbContext.StoredEvents.AddAsync(storedEvent, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StoredEventReadModel>> GetEventsAsync(
        Guid streamId,
        CancellationToken cancellationToken = default)
    {
        var events = await dbContext.StoredEvents
            .Where(e => e.StreamId == streamId)
            .OrderBy(e => e.Version)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return events
            .Select(e => new StoredEventReadModel(
                Id: e.Id,
                StreamId: e.StreamId,
                EventType: e.EventType,
                EventData: e.EventData,
                Version: e.Version,
                OccurredAt: e.OccurredAt,
                InitiatedByUserId: e.InitiatedByUserId,
                CorrelationId: e.CorrelationId))
            .ToList()
            .AsReadOnly();
    }

    private async Task<int> GetCurrentVersionAsync(
        Guid streamId,
        CancellationToken cancellationToken)
    {
        var maxVersion = await dbContext.StoredEvents
            .Where(e => e.StreamId == streamId)
            .MaxAsync(e => (int?)e.Version, cancellationToken);

        return maxVersion ?? 0;
    }
}
