using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Data;

public sealed class RestaurantDbContext(DbContextOptions<RestaurantDbContext> options) : DbContext(options)
{
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<CustomerOrder> Orders => Set<CustomerOrder>();

    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.Property(item => item.Price).HasPrecision(10, 2);
            entity.HasIndex(item => new { item.IsAvailable, item.Category });
        });

        modelBuilder.Entity<CustomerOrder>(entity =>
        {
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.HasIndex(order => order.CreatedUtc);
            entity.Property(order => order.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(order => order.TotalAmount).HasPrecision(10, 2);
            entity.Property(order => order.Fulfillment).HasMaxLength(16);
            entity.Property(order => order.CustomerName).HasMaxLength(100);
            entity.Property(order => order.Phone).HasMaxLength(30);
            entity.Property(order => order.Email).HasMaxLength(254);
            entity.Property(order => order.Address).HasMaxLength(300);
            entity.Property(order => order.Notes).HasMaxLength(1000);
        });

        modelBuilder.Entity<OrderLine>(entity =>
        {
            entity.Property(line => line.ItemName).HasMaxLength(80);
            entity.Property(line => line.UnitPrice).HasPrecision(10, 2);
            entity.HasOne(line => line.MenuItem)
                .WithMany()
                .HasForeignKey(line => line.MenuItemId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
