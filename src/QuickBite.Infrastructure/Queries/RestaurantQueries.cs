using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Infrastructure.Data;

namespace QuickBite.Infrastructure.Queries;

internal class RestaurantQueries(AppDbContext db) : IRestaurantQueries
{
    public Task<PagedResult<RestaurantResponse>> ListAsync(ListRestaurantsQuery query, CancellationToken ct)
    {
        var restaurants = db.Restaurants.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim().ToLower();
            restaurants = restaurants.Where(r => r.City.ToLower() == city);
        }

        if (query.OpenOnly) restaurants = restaurants.Where(r => r.IsOpen);

        var descending = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        var sorted = string.Equals(query.SortBy, "joinedAt", StringComparison.OrdinalIgnoreCase)
            ? descending ? restaurants.OrderByDescending(r => r.JoinedAt) : restaurants.OrderBy(r => r.JoinedAt)
            : descending ? restaurants.OrderByDescending(r => r.Name) : restaurants.OrderBy(r => r.Name);

        return sorted
            .ThenBy(r => r.Id) // tie-breaker keeps pages stable
            .Select(r => new RestaurantResponse(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt))
            .ToPagedResultAsync(query, ct);
    }

    public Task<RestaurantDetailsResponse?> GetDetailsAsync(Guid id, CancellationToken ct) =>
        db.Restaurants
            .Where(r => r.Id == id)
            .Select(r => new RestaurantDetailsResponse(
                r.Id, r.Name, r.City, r.IsOpen,
                db.Dishes.Count(d => d.RestaurantId == r.Id && d.IsAvailable)))
            .SingleOrDefaultAsync(ct);
}
