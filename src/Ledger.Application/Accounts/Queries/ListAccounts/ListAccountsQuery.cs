using Ledger.Application.Common.Pagination;
using Ledger.Application.DTOs;
using MediatR;

namespace Ledger.Application.Accounts.Queries.ListAccounts;

/// <summary>
/// Returns a paginated list of accounts, optionally filtered by owner.
/// Demonstrates the Query side of CQRS reading directly from the read model.
/// </summary>
public sealed record ListAccountsQuery(
    string? OwnerId = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<AccountDto>>;
