using System.ComponentModel.DataAnnotations;

namespace QuickBite.Domain.Common;

/// <summary>Rejects amounts with more than two decimal places instead of silently rounding them.</summary>
public class MaxTwoDecimalsAttribute : ValidationAttribute
{
    public MaxTwoDecimalsAttribute() : base("{0} can have at most 2 decimal places.") { }

    public override bool IsValid(object? value) =>
        value is null || value is decimal amount && decimal.Round(amount, 2) == amount;
}
