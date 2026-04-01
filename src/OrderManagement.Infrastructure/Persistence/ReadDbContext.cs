using Microsoft.EntityFrameworkCore;
using OrderManagement.Infrastructure.Persistence.Models;

namespace OrderManagement.Infrastructure.Persistence;

public class ReadDbContext : DbContext
{
    public ReadDbContext(DbContextOptions<ReadDbContext> options) : base(options) { }

    public DbSet<OrderDetailReadModel> OrderDetails => Set<OrderDetailReadModel>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("read");

        builder.Entity<OrderDetailReadModel>(e => {
            e.ToTable("orders");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CustomerId);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.CreatedAt);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.OrderId);
        });

        builder.Entity<OrderItemReadModel>(e => {
            e.ToTable("order_items");
            e.HasKey(x => x.Id);
        });
    }
}
