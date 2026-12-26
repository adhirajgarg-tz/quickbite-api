using QuickBite.Application.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct);
    void Add(Order order);
}

public interface IOrderQueries
{
    Task<OrderResponse?> GetAsync(Guid id, CancellationToken ct);
    Task<PagedResult<OrderSummaryResponse>> GetHistoryAsync(
        Guid customerId, OrderHistoryQuery query, CancellationToken ct);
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
