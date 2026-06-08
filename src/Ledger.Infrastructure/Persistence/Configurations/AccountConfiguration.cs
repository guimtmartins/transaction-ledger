using Ledger.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures the Account read-model table.
/// This is a denormalized projection kept in sync when events are published.
/// It exists purely for query performance — the event store is still the source of truth.
/// </summary>
public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.OwnerId)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(a => a.OwnerName)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>() // Store as string for readability in DB
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        // Money value object — stored as owned entity (two columns: amount + currency)
        builder.OwnsOne(a => a.Balance, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("balance_amount")
                .HasPrecision(18, 4)
                .IsRequired();

            money.Property(m => m.Currency)
                .HasColumnName("balance_currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        builder.HasIndex(a => a.OwnerId)
            .HasDatabaseName("ix_accounts_owner_id");
    }
}
