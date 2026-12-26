using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

/// <summary>Write side: loads and stores the aggregate.</summary>
public interface IRestaurantRepository
{
    Task<Restaurant?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    void Add(Restaurant restaurant);
}

/// <summary>Read side: returns response shapes directly, without loading aggregates.</summary>
public interface IRestaurantQueries
{
    Task<PagedResult<RestaurantResponse>> ListAsync(ListRestaurantsQuery query, CancellationToken ct);
    Task<RestaurantDetailsResponse?> GetDetailsAsync(Guid id, CancellationToken ct);
}

public record RestaurantResponse(Guid Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt)
{
    public static RestaurantResponse From(Restaurant r) => new(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt);
}

public record RestaurantDetailsResponse(Guid Id, string Name, string City, bool IsOpen, int AvailableDishCount);
