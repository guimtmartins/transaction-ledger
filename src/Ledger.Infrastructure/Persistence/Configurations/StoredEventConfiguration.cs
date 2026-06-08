using Ledger.Infrastructure.EventStore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure.Persistence.Configurations;

public sealed class StoredEventConfiguration : IEntityTypeConfiguration<StoredEvent>
{
    public void Configure(EntityTypeBuilder<StoredEvent> builder)
    {
        builder.ToTable("stored_events");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .UseIdentityAlwaysColumn(); // PostgreSQL GENERATED ALWAYS AS IDENTITY

        builder.Property(e => e.StreamId)
            .IsRequired();

        builder.Property(e => e.EventType)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(e => e.EventData)
            .HasColumnType("jsonb") // PostgreSQL native JSON — enables JSON operators
            .IsRequired();

        builder.Property(e => e.Version)
            .IsRequired();

        builder.Property(e => e.OccurredAt)
            .IsRequired();

        builder.Property(e => e.InitiatedByUserId)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(e => e.CorrelationId)
            .HasMaxLength(128)
            .IsRequired();

        // Composite unique: ensures no duplicate versions per stream (optimistic concurrency)
        builder.HasIndex(e => new { e.StreamId, e.Version })
            .IsUnique()
            .HasDatabaseName("ix_stored_events_stream_version");

        // Fast lookups by stream for event replay
        builder.HasIndex(e => e.StreamId)
            .HasDatabaseName("ix_stored_events_stream_id");
    }
}
