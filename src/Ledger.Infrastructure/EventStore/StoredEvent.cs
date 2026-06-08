namespace Ledger.Infrastructure.EventStore;

/// <summary>
/// Represents a persisted domain event in the event store.
///
/// Design decisions:
/// - EventData is stored as JSON (string) for human readability and portability.
/// - EventType is the full CLR type name — used for deserialization during replay.
/// - StreamId is the aggregate ID (AccountId), grouping all events per aggregate.
/// - Version enables optimistic concurrency and ordered replay.
/// - This table is APPEND-ONLY — no updates or deletes, ever.
/// </summary>
public sealed class StoredEvent
{
    public long Id { get; private set; }

    /// <summary>The aggregate instance this event belongs to (e.g. AccountId).</summary>
    public Guid StreamId { get; private set; }

    /// <summary>Full CLR type name used for deserialization.</summary>
    public string EventType { get; private set; } = string.Empty;

    /// <summary>JSON-serialised payload of the domain event.</summary>
    public string EventData { get; private set; } = string.Empty;

    /// <summary>Monotonically increasing version per stream — enforces ordering.</summary>
    public int Version { get; private set; }

    /// <summary>UTC timestamp recorded by the infrastructure layer.</summary>
    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>The user who triggered the operation (for APRA-style audit).</summary>
    public string InitiatedByUserId { get; private set; } = string.Empty;

    /// <summary>Correlation ID for distributed tracing across service boundaries.</summary>
    public string CorrelationId { get; private set; } = string.Empty;

    // Private constructor — events are only created by the event store writer
    private StoredEvent() { }

    public static StoredEvent Create(
        Guid streamId,
        string eventType,
        string eventData,
        int version,
        string initiatedByUserId,
        string correlationId) =>
        new()
        {
            StreamId = streamId,
            EventType = eventType,
            EventData = eventData,
            Version = version,
            OccurredAt = DateTimeOffset.UtcNow,
            InitiatedByUserId = initiatedByUserId,
            CorrelationId = correlationId
        };
}
