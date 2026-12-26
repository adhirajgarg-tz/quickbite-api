using QuickBite.Domain.Dishes;
using QuickBite.Domain.Common;
using QuickBite.Application.Common;
using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Dishes;

/// <summary>Used to add and to edit a dish, so both follow the same rules.</summary>
public class DishRequest
{
    [Required, MaxLength(100)]
    [NoNullCharacter]
    public string? Name { get; init; }

    [MaxLength(500)]
    [NoNullCharacter]
    public string? Description { get; init; }

    [Required]
    [Range(typeof(decimal), "0.01", "10000", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Price must be greater than 0 and at most 10000.")]
    [MaxTwoDecimals]
    public decimal? Price { get; init; }

    [Required, EnumDataType(typeof(DishCategory))]
    public DishCategory? Category { get; init; }

    /// <summary>Optional. Left out, a new dish is not vegetarian and an edited dish keeps its value.</summary>
    public bool? IsVegetarian { get; init; }
}

public class SetAvailabilityRequest
{
    [Required]
    public bool? IsAvailable { get; init; }
}

public class MenuQuery : PageQuery
{
    [EnumDataType(typeof(DishCategory))]
    public DishCategory? Category { get; init; }

    public decimal? MaxPrice { get; init; }
    public bool AvailableOnly { get; init; }
    public bool VegetarianOnly { get; init; }

    [RegularExpression("(?i)^(name|price)$", ErrorMessage = "sortBy must be 'name' or 'price'.")]
    public string SortBy { get; init; } = "name";

    [RegularExpression("(?i)^(asc|desc)$", ErrorMessage = "sortOrder must be 'asc' or 'desc'.")]
    public string SortOrder { get; init; } = "asc";
}

public record DishResponse(
    Guid Id, Guid RestaurantId, string Name, string? Description,
    decimal Price, DishCategory Category, bool IsAvailable, bool IsVegetarian);
