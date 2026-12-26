using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

/// <summary>A fee applies below the threshold; delivery is free from the threshold upwards.</summary>
public record DeliveryFeePolicy
{
    public DeliveryFeePolicy(decimal amount, decimal freeDeliveryThreshold)
    {
        if (amount < 0 || !Money.IsExact(amount)) throw new ArgumentOutOfRangeException(nameof(amount));
        if (freeDeliveryThreshold < 0 || !Money.IsExact(freeDeliveryThreshold))
            throw new ArgumentOutOfRangeException(nameof(freeDeliveryThreshold));

        Amount = amount;
        FreeDeliveryThreshold = freeDeliveryThreshold;
    }

    public decimal Amount { get; }
    public decimal FreeDeliveryThreshold { get; }

    public decimal FeeFor(decimal subtotal) => subtotal < FreeDeliveryThreshold ? Amount : 0m;
}
