using Ledger.Domain.Common;

namespace Ledger.Domain.Events;

/// <summary>
/// Raised when funds are deposited into an account.
/// Carries the full context needed to reconstruct balance via event replay.
/// </summary>
public sealed record MoneyDepositedEvent(
    Guid AccountId,
    Guid TransactionId,
    decimal Amount,
    string Currency,
    string Description,
    string InitiatedByUserId) : DomainEvent;
