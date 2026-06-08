using Ledger.Domain.Common;

namespace Ledger.Domain.Events;

/// <summary>
/// Raised when a new account is opened.
/// This event is the canonical record of account creation in the event store.
/// </summary>
public sealed record AccountCreatedEvent(
    Guid AccountId,
    string OwnerId,
    string OwnerName,
    string Currency,
    DateTimeOffset CreatedAt) : DomainEvent;
