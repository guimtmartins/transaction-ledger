using System.Text.Json;
using Ledger.Domain.Common;
using Ledger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.EventStore;

/// <summary>
/// Writes domain events to the immutable event store.
///
/// Responsibilities:
/// - Serialize domain events to JSON and persist as StoredEvent rows.
/// - Enforce optimistic concurrency via the unique (StreamId, Version) index.
/// - Accept a correlation ID for distributed tracing.
///
/// The event store is append-only by design.
/// No update or delete operations are ever performed on this table.
/// </summary>
public sealed class EventStoreRepository(LedgerDbContext dbContext)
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

    public async Task<IReadOnlyList<StoredEvent>> GetEventsAsync(
        Guid streamId,
        CancellationToken cancellationToken = default) =>
        await dbContext.StoredEvents
            .Where(e => e.StreamId == streamId)
            .OrderBy(e => e.Version)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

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
