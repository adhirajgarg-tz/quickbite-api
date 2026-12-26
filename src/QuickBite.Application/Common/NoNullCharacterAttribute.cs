using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Common;

/// <summary>PostgreSQL cannot store the null character, so text containing it is rejected as bad input.</summary>
public class NoNullCharacterAttribute : ValidationAttribute
{
    public NoNullCharacterAttribute() : base("{0} contains a character that is not allowed.") { }

    public override bool IsValid(object? value) => value is not string text || !text.Contains('\0');
}
