using QuickBite.Domain.Dishes;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;

namespace QuickBite.Application.Dishes;

public class EditDishHandler(IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(
        Guid restaurantId, Guid dishId, DishRequest request, CancellationToken ct)
    {
        var dish = await dishes.GetAsync(restaurantId, dishId, ct) ?? throw new NotFoundException("Dish", dishId);

        // Leaving isVegetarian out keeps the current value.
        dish.Update(request.Name!, request.Description, request.Price!.Value, Enum.Parse<DishCategory>(request.Category!, ignoreCase: true),
            request.IsVegetarian ?? dish.IsVegetarian);

        await unitOfWork.SaveChangesAsync(ct);
        return DishResponse.From(dish);
    }
}
