using Ledger.Domain.Common;

namespace Ledger.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the event store defined in the Application layer.
/// Infrastructure provides the concrete implementation.
/// This keeps Application free of any persistence concerns (Clean Architecture).
/// </summary>
public interface IEventStoreRepository
{
    Task AppendEventsAsync(
        Guid streamId,
        IEnumerable<DomainEvent> events,
        string initiatedByUserId,
        string correlationId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StoredEventReadModel>> GetEventsAsync(
        Guid streamId,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<StoredEventReadModel> Items, int TotalCount)> GetEventsPagedAsync(
        Guid streamId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Read model returned by the event store — Application-layer DTO, not the infrastructure entity.
/// </summary>
public sealed record StoredEventReadModel(
    long Id,
    Guid StreamId,
    string EventType,
    string EventData,
    int Version,
    DateTimeOffset OccurredAt,
    string InitiatedByUserId,
    string CorrelationId);
