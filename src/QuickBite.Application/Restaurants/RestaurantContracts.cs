using QuickBite.Application.Common;
using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Restaurants;

public class CreateRestaurantRequest
{
    [Required, MaxLength(100)]
    [NoNullCharacter]
    public string? Name { get; init; }

    [Required]
    [NoNullCharacter]
    public string? City { get; init; }
}

public class SetOpenStatusRequest
{
    [Required]
    public bool? IsOpen { get; init; }
}

public class RestaurantListQuery : PageQuery
{
    [NoNullCharacter]
    public string? City { get; init; }
    public bool OpenOnly { get; init; }

    [RegularExpression("(?i)^(name|joinedAt)$", ErrorMessage = "sortBy must be 'name' or 'joinedAt'.")]
    public string SortBy { get; init; } = "name";

    [RegularExpression("(?i)^(asc|desc)$", ErrorMessage = "sortOrder must be 'asc' or 'desc'.")]
    public string SortOrder { get; init; } = "asc";
}

public record RestaurantResponse(Guid Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt);

public record RestaurantDetailsResponse(Guid Id, string Name, string City, bool IsOpen, int AvailableDishCount);
