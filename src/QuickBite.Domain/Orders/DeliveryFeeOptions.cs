using QuickBite.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace QuickBite.Domain.Orders;

/// <summary>Bound to the "DeliveryFee" configuration section.</summary>
public class DeliveryFeeOptions
{
    [Range(0, 100_000), MaxTwoDecimals]
    public decimal Amount { get; set; } = 40m;

    [Range(0, 10_000_000), MaxTwoDecimals]
    public decimal FreeDeliveryThreshold { get; set; } = 500m;
}
