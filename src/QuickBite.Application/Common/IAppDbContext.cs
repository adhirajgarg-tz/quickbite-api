using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Common;

/// <summary>What the use cases need from the database. Infrastructure provides it.</summary>
public interface IAppDbContext
{
    DbSet<Restaurant> Restaurants { get; }
    DbSet<Dish> Dishes { get; }
    DbSet<Customer> Customers { get; }
    DbSet<Order> Orders { get; }

    /// <exception cref="Domain.Common.ConflictException">
    /// A unique value is already taken, or someone else changed the same record.
    /// </exception>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
