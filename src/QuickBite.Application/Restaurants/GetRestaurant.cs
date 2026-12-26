using QuickBite.Domain.Common;

namespace QuickBite.Application.Restaurants;

public class GetRestaurantHandler(IRestaurantQueries queries)
{
    public async Task<RestaurantDetailsResponse> HandleAsync(Guid id, CancellationToken ct) =>
        await queries.GetDetailsAsync(id, ct) ?? throw new NotFoundException("Restaurant", id);
}
