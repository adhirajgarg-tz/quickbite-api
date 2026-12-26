using QuickBite.Domain.Orders;
using QuickBite.Application.Common;
using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Orders;

public class PlaceOrderRequest : IValidatableObject
{
    [Required]
    public Guid? CustomerId { get; init; }

    [Required]
    public Guid? RestaurantId { get; init; }

    [Required, MinLength(1), MaxLength(20)]
    public List<OrderLineRequest>? Items { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Items!.Any(i => i is null))
            yield return new ValidationResult("Items cannot contain null.", [nameof(Items)]);
        else if (Items!.Select(i => i.DishId).Distinct().Count() != Items!.Count)
            yield return new ValidationResult(
                "The same dish cannot appear twice; increase its quantity instead.", [nameof(Items)]);
    }
}

public class OrderLineRequest
{
    [Required]
    public Guid? DishId { get; init; }

    [Required, Range(1, 10)]
    public int? Quantity { get; init; }
}

public class CancelOrderRequest
{
    [Required, MaxLength(250)]
    [NoNullCharacter]
    public string? Reason { get; init; }
}

public class SetOrderStatusRequest
{
    [Required, EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; init; }
}

public class OrderHistoryQuery : PageQuery
{
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; init; }
}

public record OrderResponse(
    Guid Id,
    OrderStatus Status,
    Guid RestaurantId,
    string RestaurantName,
    Guid CustomerId,
    string CustomerName,
    DateTimeOffset PlacedAt,
    DateTimeOffset StatusChangedAt,
    IReadOnlyList<OrderItemResponse> Items,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Total,
    string? CancellationReason,
    DateTimeOffset? CancelledAt);

public record OrderItemResponse(Guid DishId, string DishName, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderSummaryResponse(
    Guid Id, string RestaurantName, int DishCount, decimal Total, OrderStatus Status, DateTimeOffset PlacedAt);
