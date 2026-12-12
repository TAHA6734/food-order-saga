using Microsoft.EntityFrameworkCore;
using OrderService.Domain;

namespace OrderService.Infrastructure;

public class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Order>().Property(o => o.CustomerEmail).HasMaxLength(320);
        // Durum DB'de okunur metin olarak dursun ("Pending"), sayı olarak değil.
        b.Entity<Order>().Property(o => o.Status).HasConversion<string>().HasMaxLength(32);
        b.Entity<Order>().Property(o => o.TotalAmount).HasPrecision(10, 2);
    }
}
