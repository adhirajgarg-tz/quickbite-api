using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Domain.Orders;

/// <summary>
/// Aggregate root and financial record. Prices are fixed when the order is placed; afterwards only the
/// status moves, and only through the methods here.
/// </summary>
public class Order : Entity
{
    public const int MaxDishes = 20;
    public const int MinQuantity = 1;
    public const int MaxQuantity = 10;
    public const int CancellationReasonMaxLength = 250;

    private readonly List<OrderItem> _items = [];

    private Order() { }

    public Guid CustomerId { get; private set; }
    public Guid RestaurantId { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DeliveryFee { get; private set; }
    public decimal Total { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }
    public DateTimeOffset StatusChangedAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    /// <param name="dishes">The requested dishes that exist, from any restaurant.</param>
    public static Order Place(
        Guid customerId,
        Restaurant restaurant,
        IReadOnlyCollection<RequestedItem> requested,
        IReadOnlyCollection<Dish> dishes,
        DeliveryFeePolicy deliveryFee,
        DateTimeOffset now)
    {
        EnsureValidContents(requested);

        if (!restaurant.IsOpen)
            throw new BusinessRuleException($"'{restaurant.Name}' is closed and is not taking orders.");

        var byId = dishes.ToDictionary(d => d.Id);
        var problems = new List<string>();

        foreach (var item in requested)
        {
            if (!byId.TryGetValue(item.DishId, out var dish))
                problems.Add($"dish '{item.DishId}' is not on this restaurant's menu");
            else if (dish.RestaurantId != restaurant.Id)
                problems.Add($"'{dish.Name}' belongs to another restaurant");
            else if (!dish.IsAvailable)
                problems.Add($"'{dish.Name}' is currently unavailable");
        }

        if (problems.Count > 0)
            throw new BusinessRuleException($"The order cannot be placed: {string.Join("; ", problems)}.");

        var order = new Order
        {
            Id = NewId(),
            CustomerId = customerId,
            RestaurantId = restaurant.Id,
            Status = OrderStatus.Placed,
            PlacedAt = now,
            StatusChangedAt = now
        };

        order._items.AddRange(requested.Select(item => new OrderItem(byId[item.DishId], item.Quantity)));
        order.Subtotal = order._items.Sum(i => i.LineTotal);
        order.DeliveryFee = deliveryFee.FeeFor(order.Subtotal);
        order.Total = order.Subtotal + order.DeliveryFee;
        return order;
    }

    /// <summary>Moves one step forward: Placed, Preparing, OutForDelivery, Delivered.</summary>
    public void AdvanceTo(OrderStatus target, DateTimeOffset now)
    {
        OrderStatus? next = Status switch
        {
            OrderStatus.Placed => OrderStatus.Preparing,
            OrderStatus.Preparing => OrderStatus.OutForDelivery,
            OrderStatus.OutForDelivery => OrderStatus.Delivered,
            _ => null
        };

        if (target != next)
            throw new ConflictException($"An order that is {Status} cannot move to {target}.");

        Status = target;
        StatusChangedAt = now;
    }

    public void Cancel(string reason, DateTimeOffset now)
    {
        var validReason = Guard.Text(reason, nameof(reason), CancellationReasonMaxLength);

        if (Status != OrderStatus.Placed)
            throw new ConflictException($"Only a Placed order can be cancelled; this order is {Status}.");

        Status = OrderStatus.Cancelled;
        StatusChangedAt = now;
        CancelledAt = now;
        CancellationReason = validReason;
    }

    private static void EnsureValidContents(IReadOnlyCollection<RequestedItem> requested)
    {
        var valid = requested.Count is >= 1 and <= MaxDishes
                    && requested.All(i => i.Quantity is >= MinQuantity and <= MaxQuantity)
                    && requested.Select(i => i.DishId).Distinct().Count() == requested.Count;

        if (!valid) throw new ArgumentException("The order contents are invalid.", nameof(requested));
    }
}
