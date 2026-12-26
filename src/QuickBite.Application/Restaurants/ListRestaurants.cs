using FluentValidation;
using QuickBite.Application.Common;

namespace QuickBite.Application.Restaurants;

public class ListRestaurantsQuery : PageQuery
{
    public string? City { get; init; }
    public bool OpenOnly { get; init; }
    public string? SortBy { get; init; }
    public string? SortOrder { get; init; }
}

public class ListRestaurantsValidator : AbstractValidator<ListRestaurantsQuery>
{
    public ListRestaurantsValidator()
    {
        this.AddPagingRules();
        RuleFor(q => q.City).NoNullCharacter();
        RuleFor(q => q.SortBy).OneOf("name", "joinedAt");
        RuleFor(q => q.SortOrder).OneOf("asc", "desc");
    }
}

public class ListRestaurantsHandler(IRestaurantQueries queries)
{
    public Task<PagedResult<RestaurantResponse>> HandleAsync(ListRestaurantsQuery query, CancellationToken ct) =>
        queries.ListAsync(query, ct);
}
