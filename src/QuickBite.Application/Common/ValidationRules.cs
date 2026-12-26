using FluentValidation;

namespace QuickBite.Application.Common;

public static class ValidationRules
{
    public static void AddPagingRules<T>(this AbstractValidator<T> validator) where T : PageQuery
    {
        validator.RuleFor(q => q.Page).InclusiveBetween(1, PageQuery.MaxPage);
        validator.RuleFor(q => q.PageSize).InclusiveBetween(1, PageQuery.MaxPageSize);
    }

    /// <summary>PostgreSQL cannot store the null character, so it is rejected as bad input.</summary>
    public static IRuleBuilderOptions<T, string?> NoNullCharacter<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => value is null || !value.Contains('\0'))
            .WithMessage("'{PropertyName}' contains a character that is not allowed.");

    public static IRuleBuilderOptions<T, string?> OneOf<T>(this IRuleBuilder<T, string?> rule, params string[] allowed) =>
        rule.Must(value => string.IsNullOrEmpty(value) || allowed.Contains(value, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"'{{PropertyName}}' must be one of: {string.Join(", ", allowed)}.");
}
