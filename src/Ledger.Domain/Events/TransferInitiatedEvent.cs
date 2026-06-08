using Ledger.Domain.Common;

namespace Ledger.Domain.Events;

/// <summary>
/// Raised on the source account when a transfer is initiated.
/// Paired with <see cref="TransferReceivedEvent"/> on the destination account.
/// Together they form the two sides of an atomic transfer operation.
/// </summary>
public sealed record TransferInitiatedEvent(
    Guid SourceAccountId,
    Guid DestinationAccountId,
    Guid TransferId,
    decimal Amount,
    string Currency,
    string Description,
    string InitiatedByUserId) : DomainEvent;
