using Microsoft.EntityFrameworkCore;
using RestaurantService.Domain;

namespace RestaurantService.Infrastructure;

public class RestaurantDbContext(DbContextOptions<RestaurantDbContext> options) : DbContext(options)
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Restaurant>().Property(r => r.Name).HasMaxLength(200);
        b.Entity<MenuItem>().Property(m => m.Name).HasMaxLength(200);
        b.Entity<MenuItem>().Property(m => m.Price).HasPrecision(10, 2);

        // Seed: migration'ın içine yazılır, her ortamda aynı başlangıç verisi.
        b.Entity<Restaurant>().HasData(
            new Restaurant { Id = 1, Name = "Kebapçı Halil" },
            new Restaurant { Id = 2, Name = "Pizza Napoli" },
            new Restaurant { Id = 3, Name = "Ev Yemekleri Ayşe" });

        b.Entity<MenuItem>().HasData(
            new MenuItem { Id = 1, RestaurantId = 1, Name = "Adana Kebap", Price = 320m, Stock = 30 },
            new MenuItem { Id = 2, RestaurantId = 1, Name = "Lahmacun", Price = 90m, Stock = 50 },
            new MenuItem { Id = 3, RestaurantId = 1, Name = "Ayran", Price = 30m, Stock = 100 },
            new MenuItem { Id = 4, RestaurantId = 2, Name = "Margherita", Price = 280m, Stock = 20 },
            new MenuItem { Id = 5, RestaurantId = 2, Name = "Quattro Formaggi", Price = 360m, Stock = 15 },
            new MenuItem { Id = 6, RestaurantId = 2, Name = "Tiramisu", Price = 150m, Stock = 2 },
            new MenuItem { Id = 7, RestaurantId = 3, Name = "Kuru Fasulye", Price = 140m, Stock = 40 },
            new MenuItem { Id = 8, RestaurantId = 3, Name = "Pilav", Price = 60m, Stock = 40 },
            new MenuItem { Id = 9, RestaurantId = 3, Name = "Sütlaç", Price = 80m, Stock = 25 });
    }
}
