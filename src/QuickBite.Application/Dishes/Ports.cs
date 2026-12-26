using QuickBite.Application.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

public interface IDishRepository
{
    Task<Dish?> GetAsync(Guid restaurantId, Guid dishId, CancellationToken ct);
    Task<IReadOnlyList<Dish>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    void Add(Dish dish);
}

public interface IDishQueries
{
    Task<PagedResult<DishResponse>> GetMenuAsync(Guid restaurantId, GetMenuQuery query, CancellationToken ct);
}

public record DishResponse(
    Guid Id, Guid RestaurantId, string Name, string? Description,
    decimal Price, DishCategory Category, bool IsAvailable, bool IsVegetarian)
{
    public static DishResponse From(Dish d) => new(
        d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian);
}
