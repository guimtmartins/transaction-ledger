using Ledger.Application.Common.Interfaces;
using Ledger.Application.DTOs;
using Ledger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Repositories;

/// <summary>
/// Read-only implementation using EF Core projections.
/// Uses AsNoTracking + Select projection — never loads the full aggregate.
/// This is the correct CQRS query pattern: thin, fast, direct to DB.
/// </summary>
public sealed class AccountReadRepository(LedgerDbContext dbContext) : IAccountReadRepository
{
    public async Task<(IReadOnlyList<AccountDto> Items, int TotalCount)> ListAsync(
        string? ownerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Accounts.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(ownerId))
            query = query.Where(a => a.OwnerId == ownerId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AccountDto(
                a.Id,
                a.OwnerId,
                a.OwnerName,
                a.Balance.Amount,
                a.Balance.Currency,
                a.Status.ToString(),
                a.CreatedAt))
            .ToListAsync(cancellationToken);

        return (items.AsReadOnly(), totalCount);
    }
}
