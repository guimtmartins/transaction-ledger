namespace Ledger.Application.DTOs;

/// <summary>
/// Projection of a stored event for audit trail queries.
/// Maps directly from the event store — represents an immutable historical fact.
/// </summary>
public sealed record TransactionDto(
    long Id,
    Guid StreamId,
    string EventType,
    string EventData,
    int Version,
    DateTimeOffset OccurredAt,
    string InitiatedByUserId,
    string CorrelationId);
