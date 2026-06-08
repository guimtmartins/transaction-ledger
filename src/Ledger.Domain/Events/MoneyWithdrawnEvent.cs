using Ledger.Domain.Common;

namespace Ledger.Domain.Events;

/// <summary>
/// Raised when funds are withdrawn from an account.
/// The domain enforces overdraft protection before this event is created.
/// </summary>
public sealed record MoneyWithdrawnEvent(
    Guid AccountId,
    Guid TransactionId,
    decimal Amount,
    string Currency,
    string Description,
    string InitiatedByUserId) : DomainEvent;
