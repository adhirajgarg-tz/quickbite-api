using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;

namespace QuickBite.Application.Restaurants;

public record SetOpenStatusRequest(bool? IsOpen);

public class SetOpenStatusValidator : AbstractValidator<SetOpenStatusRequest>
{
    public SetOpenStatusValidator() => RuleFor(r => r.IsOpen).NotNull();
}

public class SetOpenStatusHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork)
{
    public async Task<RestaurantResponse> HandleAsync(Guid id, SetOpenStatusRequest request, CancellationToken ct)
    {
        var restaurant = await restaurants.GetByIdAsync(id, ct) ?? throw new NotFoundException("Restaurant", id);

        if (request.IsOpen!.Value) restaurant.Open();
        else restaurant.Close();

        await unitOfWork.SaveChangesAsync(ct);
        return RestaurantResponse.From(restaurant);
    }
}
