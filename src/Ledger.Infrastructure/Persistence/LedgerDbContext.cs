using Ledger.Domain.Accounts;
using Ledger.Infrastructure.EventStore;
using Ledger.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistence;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    // Write-model (event store — source of truth)
    public DbSet<StoredEvent> StoredEvents => Set<StoredEvent>();

    // Read-model (projected/denormalized for queries)
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // DomainEvent is an in-memory abstraction — never mapped to a DB table.
        // Without this, EF auto-discovers it via the Account.DomainEvents navigation.
        modelBuilder.Ignore<Ledger.Domain.Common.DomainEvent>();

        modelBuilder.ApplyConfiguration(new StoredEventConfiguration());
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
    }
}
