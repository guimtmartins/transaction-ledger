using Ledger.Application.DTOs;
using MediatR;

namespace Ledger.Application.Accounts.Queries.GetTransactionHistory;

/// <summary>
/// Returns the full event stream for an account — the immutable audit trail.
/// This is the "Event Sourcing" killer feature: every state change is visible.
/// </summary>
public sealed record GetTransactionHistoryQuery(Guid AccountId) : IRequest<IReadOnlyList<TransactionDto>>;
