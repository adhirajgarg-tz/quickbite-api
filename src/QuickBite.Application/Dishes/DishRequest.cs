using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Application.Dishes;

/// <summary>Used to add and to edit a dish, so both follow the same rules.</summary>
public record DishRequest(
    string? Name, string? Description, decimal? Price, string? Category, bool? IsVegetarian = null);

public class DishRequestValidator : AbstractValidator<DishRequest>
{
    public DishRequestValidator()
    {
        RuleFor(d => d.Name).NotEmpty().MaximumLength(Dish.NameMaxLength).NoNullCharacter();
        RuleFor(d => d.Description).MaximumLength(Dish.DescriptionMaxLength).NoNullCharacter();
        RuleFor(d => d.Price)
            .NotNull()
            .Must(price => price is null || Dish.IsValidPrice(price.Value))
            .WithMessage($"Price must be greater than 0, at most {Dish.MaxPrice}, with at most 2 decimal places.");
        RuleFor(d => d.Category).NotEmpty().OneOf(Enum.GetNames<DishCategory>());
    }
}
