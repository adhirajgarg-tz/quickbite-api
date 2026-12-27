using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

public class AddDishHandler(IRestaurantRepository restaurants, IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(Guid restaurantId, DishRequest request, CancellationToken ct)
    {
        if (!await restaurants.ExistsAsync(restaurantId, ct))
            throw new NotFoundException("Restaurant", restaurantId);

        var dish = Dish.Create(restaurantId, request.Name!, request.Description, request.Price!.Value,
            Enum.Parse<DishCategory>(request.Category!, ignoreCase: true), request.IsVegetarian ?? false);

        dishes.Add(dish);
        await unitOfWork.SaveChangesAsync(ct);

        return DishResponse.From(dish);
    }
}
