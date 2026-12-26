using QuickBite.Domain.Dishes;
using QuickBite.Domain.Common;
using QuickBite.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace QuickBite.Application.Dishes;

public class DishService(IAppDbContext db)
{
    public async Task<DishResponse> AddAsync(Guid restaurantId, DishRequest request, CancellationToken ct)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);

        var dish = new Dish { RestaurantId = restaurantId, Name = request.Name!.Trim() };
        Apply(dish, request);

        db.Dishes.Add(dish);
        await db.SaveChangesAsync(ct);
        return ToResponse(dish);
    }

    public async Task<DishResponse> EditAsync(Guid restaurantId, Guid dishId, DishRequest request, CancellationToken ct)
    {
        var dish = await FindAsync(restaurantId, dishId, ct);
        Apply(dish, request);
        await db.SaveChangesAsync(ct);
        return ToResponse(dish);
    }

    public async Task<DishResponse> SetAvailabilityAsync(
        Guid restaurantId, Guid dishId, bool isAvailable, CancellationToken ct)
    {
        var dish = await FindAsync(restaurantId, dishId, ct);
        dish.IsAvailable = isAvailable;
        await db.SaveChangesAsync(ct);
        return ToResponse(dish);
    }

    public async Task<PagedResult<DishResponse>> GetMenuAsync(Guid restaurantId, MenuQuery query, CancellationToken ct)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);

        var dishes = db.Dishes.AsNoTracking().Where(d => d.RestaurantId == restaurantId);

        if (query.Category is { } category) dishes = dishes.Where(d => d.Category == category);
        if (query.MaxPrice is { } maxPrice) dishes = dishes.Where(d => d.Price <= maxPrice);
        if (query.AvailableOnly) dishes = dishes.Where(d => d.IsAvailable);
        if (query.VegetarianOnly) dishes = dishes.Where(d => d.IsVegetarian);

        var descending = query.SortOrder.Equals("desc", StringComparison.OrdinalIgnoreCase);
        var sorted = query.SortBy.Equals("price", StringComparison.OrdinalIgnoreCase)
            ? descending ? dishes.OrderByDescending(d => d.Price) : dishes.OrderBy(d => d.Price)
            : descending ? dishes.OrderByDescending(d => d.Name) : dishes.OrderBy(d => d.Name);

        return await sorted
            .ThenBy(d => d.Id)
            .Select(d => new DishResponse(
                d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian))
            .ToPagedResultAsync(query, ct);
    }

    private static void Apply(Dish dish, DishRequest request)
    {
        dish.Name = request.Name!.Trim();
        dish.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        dish.Price = request.Price!.Value;
        dish.Category = request.Category!.Value;
        dish.IsVegetarian = request.IsVegetarian ?? dish.IsVegetarian;
    }

    private async Task EnsureRestaurantExistsAsync(Guid restaurantId, CancellationToken ct)
    {
        if (!await db.Restaurants.AnyAsync(r => r.Id == restaurantId, ct))
            throw new NotFoundException("Restaurant", restaurantId);
    }

    private async Task<Dish> FindAsync(Guid restaurantId, Guid dishId, CancellationToken ct) =>
        await db.Dishes.SingleOrDefaultAsync(d => d.Id == dishId && d.RestaurantId == restaurantId, ct)
        ?? throw new NotFoundException("Dish", dishId);

    private static DishResponse ToResponse(Dish d) =>
        new(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian);
}
