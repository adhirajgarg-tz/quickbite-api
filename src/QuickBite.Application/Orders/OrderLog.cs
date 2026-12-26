using Microsoft.Extensions.Logging;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

/// <summary>Structured log messages for orders, generated at compile time.</summary>
internal static partial class OrderLog
{
    [LoggerMessage(Level = LogLevel.Information,
        Message = "Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId} for {Total}")]
    public static partial void Placed(ILogger logger, Guid orderId, Guid customerId, Guid restaurantId, decimal total);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Order {OrderId} status changed from {PreviousStatus} to {NewStatus}")]
    public static partial void StatusChanged(
        ILogger logger, Guid orderId, OrderStatus previousStatus, OrderStatus newStatus);
}
