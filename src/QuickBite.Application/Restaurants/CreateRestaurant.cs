using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Application.Restaurants;

public record CreateRestaurantRequest(string? Name, string? City);

public class CreateRestaurantValidator : AbstractValidator<CreateRestaurantRequest>
{
    public CreateRestaurantValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Restaurant.NameMaxLength).NoNullCharacter();
        RuleFor(r => r.City).NotEmpty().NoNullCharacter();
    }
}

public class CreateRestaurantHandler(IRestaurantRepository restaurants, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<RestaurantResponse> HandleAsync(CreateRestaurantRequest request, CancellationToken ct)
    {
        var restaurant = Restaurant.Onboard(request.Name!, request.City!, clock.GetUtcNow());

        restaurants.Add(restaurant);
        await unitOfWork.SaveChangesAsync(ct);

        return RestaurantResponse.From(restaurant);
    }
}
