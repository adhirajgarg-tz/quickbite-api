using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Dishes;
using QuickBite.Api.Restaurants;

namespace QuickBite.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<Dish> Dishes => Set<Dish>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Restaurant>(restaurant =>
        {
            restaurant.Property(r => r.Name).HasMaxLength(100);
            restaurant.HasIndex(r => r.City);
        });

        model.Entity<Dish>(dish =>
        {
            dish.Property(d => d.Name).HasMaxLength(100);
            dish.Property(d => d.Description).HasMaxLength(500);
            dish.Property(d => d.Price).HasPrecision(10, 2);
            dish.Property(d => d.Category).HasConversion<string>().HasMaxLength(20);
            dish.HasOne<Restaurant>().WithMany().HasForeignKey(d => d.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
