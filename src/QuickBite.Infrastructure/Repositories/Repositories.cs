using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;
using QuickBite.Infrastructure.Data;

namespace QuickBite.Infrastructure.Repositories;

internal class RestaurantRepository(AppDbContext db) : IRestaurantRepository
{
    public Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Restaurants.SingleOrDefaultAsync(r => r.Id == id, ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) => db.Restaurants.AnyAsync(r => r.Id == id, ct);

    public void Add(Restaurant restaurant) => db.Restaurants.Add(restaurant);
}

internal class DishRepository(AppDbContext db) : IDishRepository
{
    public Task<Dish?> GetAsync(Guid restaurantId, Guid dishId, CancellationToken ct) =>
        db.Dishes.SingleOrDefaultAsync(d => d.Id == dishId && d.RestaurantId == restaurantId, ct);

    public async Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await db.Dishes.Where(d => ids.Contains(d.Id)).ToListAsync(ct);

    public void Add(Dish dish) => db.Dishes.Add(dish);
}

internal class CustomerRepository(AppDbContext db) : ICustomerRepository
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) => db.Customers.AnyAsync(c => c.Id == id, ct);

    public Task<bool> EmailExistsAsync(Email email, CancellationToken ct) =>
        db.Customers.AnyAsync(c => c.Email == email, ct);

    public void Add(Customer customer) => db.Customers.Add(customer);
}

internal class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == id, ct);

    public void Add(Order order) => db.Orders.Add(order);
}
