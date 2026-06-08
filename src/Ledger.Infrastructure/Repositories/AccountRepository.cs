using Ledger.Domain.Accounts;
using Ledger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Repositories;

/// <summary>
/// Concrete implementation of <see cref="IAccountRepository"/>.
///
/// Note: In a pure Event Sourcing setup the repository would reconstruct the aggregate
/// by replaying events from the event store. Here we use the read-model for retrieval
/// (a pragmatic hybrid common in production systems) while the event store remains
/// the immutable audit trail.
/// </summary>
public sealed class AccountRepository(LedgerDbContext dbContext) : IAccountRepository
{
    public async Task<Account?> GetByIdAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        await dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken);

    public async Task AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        await dbContext.Accounts.AddAsync(account, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Account account, CancellationToken cancellationToken = default)
    {
        dbContext.Accounts.Update(account);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
