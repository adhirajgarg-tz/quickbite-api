using System.ComponentModel.DataAnnotations;

namespace QuickBite.Api.Orders;

/// <summary>Bound to the "DeliveryFee" configuration section.</summary>
public class DeliveryFeeOptions
{
    [Range(0, 100_000)]
    public decimal Amount { get; set; } = 40m;

    [Range(0, 10_000_000)]
    public decimal FreeDeliveryThreshold { get; set; } = 500m;
}
