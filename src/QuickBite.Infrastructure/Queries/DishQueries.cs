using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Dishes;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;
using QuickBite.Infrastructure.Data;

namespace QuickBite.Infrastructure.Queries;

internal class DishQueries(AppDbContext db) : IDishQueries
{
    public Task<PagedResult<DishResponse>> GetMenuAsync(Guid restaurantId, GetMenuQuery query, CancellationToken ct)
    {
        var dishes = db.Dishes.AsNoTracking().Where(d => d.RestaurantId == restaurantId);

        if (!string.IsNullOrEmpty(query.Category))
        {
            var category = Enum.Parse<DishCategory>(query.Category, ignoreCase: true);
            dishes = dishes.Where(d => d.Category == category);
        }

        if (query.MaxPrice is { } maxPrice) dishes = dishes.Where(d => d.Price <= maxPrice);
        if (query.AvailableOnly) dishes = dishes.Where(d => d.IsAvailable);
        if (query.VegetarianOnly) dishes = dishes.Where(d => d.IsVegetarian);

        var descending = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        var sorted = string.Equals(query.SortBy, "price", StringComparison.OrdinalIgnoreCase)
            ? descending ? dishes.OrderByDescending(d => d.Price) : dishes.OrderBy(d => d.Price)
            : descending ? dishes.OrderByDescending(d => d.Name) : dishes.OrderBy(d => d.Name);

        return sorted
            .ThenBy(d => d.Id)
            .Select(d => new DishResponse(
                d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian))
            .ToPagedResultAsync(query, ct);
    }
}
