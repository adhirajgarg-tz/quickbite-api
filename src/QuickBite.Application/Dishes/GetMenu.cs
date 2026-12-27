using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

public class GetMenuQuery : PageQuery
{
    public string? Category { get; init; }
    public decimal? MaxPrice { get; init; }
    public bool AvailableOnly { get; init; }
    public bool VegetarianOnly { get; init; }
    public string? SortBy { get; init; }
    public string? SortOrder { get; init; }
}

public class GetMenuValidator : AbstractValidator<GetMenuQuery>
{
    public GetMenuValidator()
    {
        this.AddPagingRules();
        RuleFor(q => q.Category).OneOf(Enum.GetNames<DishCategory>());
        RuleFor(q => q.SortBy).OneOf("name", "price");
        RuleFor(q => q.SortOrder).OneOf("asc", "desc");
    }
}

public class GetMenuHandler(IRestaurantRepository restaurants, IDishQueries queries)
{
    public async Task<PagedResult<DishResponse>> HandleAsync(
        Guid restaurantId, GetMenuQuery query, CancellationToken ct)
    {
        if (!await restaurants.ExistsAsync(restaurantId, ct))
            throw new NotFoundException("Restaurant", restaurantId);

        return await queries.GetMenuAsync(restaurantId, query, ct);
    }
}
