using QuickBite.Domain.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace QuickBite.Application.Restaurants;

public class RestaurantService(IAppDbContext db, TimeProvider clock)
{
    public async Task<RestaurantResponse> CreateAsync(CreateRestaurantRequest request, CancellationToken ct)
    {
        var restaurant = new Restaurant
        {
            Name = request.Name!.Trim(),
            City = request.City!.Trim(),
            IsOpen = false,
            JoinedAt = clock.GetUtcNow()
        };

        db.Restaurants.Add(restaurant);
        await db.SaveChangesAsync(ct);
        return ToResponse(restaurant);
    }

    public Task<PagedResult<RestaurantResponse>> ListAsync(RestaurantListQuery query, CancellationToken ct)
    {
        var restaurants = db.Restaurants.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim().ToLower();
            restaurants = restaurants.Where(r => r.City.ToLower() == city);
        }

        if (query.OpenOnly)
        {
            restaurants = restaurants.Where(r => r.IsOpen);
        }

        var descending = query.SortOrder.Equals("desc", StringComparison.OrdinalIgnoreCase);
        var sorted = query.SortBy.Equals("joinedAt", StringComparison.OrdinalIgnoreCase)
            ? descending ? restaurants.OrderByDescending(r => r.JoinedAt) : restaurants.OrderBy(r => r.JoinedAt)
            : descending ? restaurants.OrderByDescending(r => r.Name) : restaurants.OrderBy(r => r.Name);

        return sorted
            .ThenBy(r => r.Id) // tie-breaker keeps pages stable
            .Select(r => new RestaurantResponse(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt))
            .ToPagedResultAsync(query, ct);
    }

    public async Task<RestaurantDetailsResponse> GetAsync(Guid id, CancellationToken ct) =>
        await db.Restaurants
            .Where(r => r.Id == id)
            .Select(r => new RestaurantDetailsResponse(
                r.Id, r.Name, r.City, r.IsOpen,
                db.Dishes.Count(d => d.RestaurantId == r.Id && d.IsAvailable)))
            .SingleOrDefaultAsync(ct)
        ?? throw new NotFoundException("Restaurant", id);

    public async Task<RestaurantResponse> SetOpenStatusAsync(Guid id, bool isOpen, CancellationToken ct)
    {
        var restaurant = await db.Restaurants.FindAsync([id], ct)
                         ?? throw new NotFoundException("Restaurant", id);

        restaurant.IsOpen = isOpen;
        await db.SaveChangesAsync(ct);
        return ToResponse(restaurant);
    }

    private static RestaurantResponse ToResponse(Restaurant r) => new(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt);
}
