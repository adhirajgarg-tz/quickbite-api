namespace QuickBite.Domain.Common;

/// <summary>Amounts are in INR and accurate to two decimal places.</summary>
public static class Money
{
    public const int DecimalPlaces = 2;

    public static bool IsExact(decimal amount) => decimal.Round(amount, DecimalPlaces) == amount;
}
