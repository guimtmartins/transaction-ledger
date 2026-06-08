using Ledger.Application.DTOs;
using MediatR;

namespace Ledger.Application.Accounts.Queries.GetAccount;

/// <summary>
/// Query to retrieve a single account by ID.
/// Queries are read-only — they never modify state, only return data.
/// </summary>
public sealed record GetAccountQuery(Guid AccountId) : IRequest<AccountDto>;
