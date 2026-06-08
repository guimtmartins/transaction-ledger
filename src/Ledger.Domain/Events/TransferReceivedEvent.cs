using Ledger.Domain.Common;

namespace Ledger.Domain.Events;

/// <summary>
/// Raised on the destination account when it receives a transfer.
/// </summary>
public sealed record TransferReceivedEvent(
    Guid DestinationAccountId,
    Guid SourceAccountId,
    Guid TransferId,
    decimal Amount,
    string Currency,
    string Description,
    string InitiatedByUserId) : DomainEvent;
