using Microsoft.EntityFrameworkCore;
using OrderManagement.Infrastructure.Persistence.Models;

namespace OrderManagement.Infrastructure.Persistence;

public class WriteDbContext : DbContext
{
    public WriteDbContext(DbContextOptions<WriteDbContext> options) : base(options) { }

    public DbSet<StoredEvent> DomainEvents => Set<StoredEvent>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("write");

        builder.Entity<StoredEvent>(e => {
            e.ToTable("domain_events");
            e.HasKey(x => x.Id);
            e.Property(x => x.EventData).HasColumnType("jsonb");
            e.HasIndex(x => new { x.StreamId, x.Version }).IsUnique();
            e.HasIndex(x => x.OccurredAt);
        });

        builder.Entity<OutboxMessage>(e => {
            e.ToTable("outbox_messages");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.ProcessedAt).HasFilter("processed_at IS NULL");
        });
    }
}
