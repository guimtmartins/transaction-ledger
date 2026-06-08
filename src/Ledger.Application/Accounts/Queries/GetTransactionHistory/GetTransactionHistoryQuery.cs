using Ledger.Application.Common.Pagination;
using Ledger.Application.DTOs;
using MediatR;

namespace Ledger.Application.Accounts.Queries.GetTransactionHistory;

/// <summary>
/// Returns a paginated event stream for an account — the immutable audit trail.
/// Pagination is mandatory: in production an account can have millions of events.
/// </summary>
public sealed record GetTransactionHistoryQuery(
    Guid AccountId,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<TransactionDto>>;
