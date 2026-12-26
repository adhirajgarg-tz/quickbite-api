using QuickBite.Domain.Restaurants;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Common;
using QuickBite.Application.Common;
using Npgsql;
using Microsoft.EntityFrameworkCore;

namespace QuickBite.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<Dish> Dishes => Set<Dish>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // For example, the customer cancelled while the manager was starting to prepare.
            throw new ConflictException("The record was changed by someone else. Reload it and try again.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("A record with the same unique value already exists.");
        }
    }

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

        model.Entity<Customer>(customer =>
        {
            customer.Property(c => c.FullName).HasMaxLength(150);
            customer.Property(c => c.Email).HasMaxLength(254);
            customer.HasIndex(c => c.Email).IsUnique();
            customer.Property(c => c.Phone).HasMaxLength(10);
        });

        model.Entity<Order>(order =>
        {
            order.Property(o => o.Id).ValueGeneratedNever();
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.Subtotal).HasPrecision(12, 2);
            order.Property(o => o.DeliveryFee).HasPrecision(12, 2);
            order.Property(o => o.Total).HasPrecision(12, 2);
            order.Property(o => o.CancellationReason).HasMaxLength(250);
            order.Property<uint>("Version").IsRowVersion(); // PostgreSQL xmin: detects simultaneous changes
            order.HasIndex(o => new { o.CustomerId, o.PlacedAt });

            // Restrict: removing a restaurant or customer must never erase order history.
            order.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
            order.HasOne<Restaurant>().WithMany().HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);

            order.HasMany(o => o.Items).WithOne().HasForeignKey("OrderId").IsRequired();
        });

        model.Entity<OrderItem>(item =>
        {
            item.Property(i => i.DishName).HasMaxLength(100);
            item.Property(i => i.UnitPrice).HasPrecision(10, 2);
            item.Property(i => i.LineTotal).HasPrecision(12, 2);
            item.HasOne<Dish>().WithMany().HasForeignKey(i => i.DishId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
