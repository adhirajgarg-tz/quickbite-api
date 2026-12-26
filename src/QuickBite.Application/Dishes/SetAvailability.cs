using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;

namespace QuickBite.Application.Dishes;

public record SetAvailabilityRequest(bool? IsAvailable);

public class SetAvailabilityValidator : AbstractValidator<SetAvailabilityRequest>
{
    public SetAvailabilityValidator() => RuleFor(r => r.IsAvailable).NotNull();
}

public class SetAvailabilityHandler(IDishRepository dishes, IUnitOfWork unitOfWork)
{
    public async Task<DishResponse> HandleAsync(
        Guid restaurantId, Guid dishId, SetAvailabilityRequest request, CancellationToken ct)
    {
        var dish = await dishes.GetAsync(restaurantId, dishId, ct) ?? throw new NotFoundException("Dish", dishId);

        if (request.IsAvailable!.Value) dish.PutOnSale();
        else dish.TakeOffSale();

        await unitOfWork.SaveChangesAsync(ct);
        return DishResponse.From(dish);
    }
}
