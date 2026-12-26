using QuickBite.Domain.Restaurants;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Common;

namespace QuickBite.Domain.Orders;

public enum OrderStatus
{
    Placed,
    Preparing,
    OutForDelivery,
    Delivered,
    Cancelled
}

/// <summary>
/// A financial record. Prices are copied in when the order is placed and cannot be changed afterwards;
/// only the status moves, and only through the methods here.
/// </summary>
public class Order
{
    private readonly List<OrderItem> _items = [];

    private Order() { }

    public Guid Id { get; private set; }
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
    public IReadOnlyList<OrderItem> Items => _items;

    /// <summary>Applies the business rules and prices the order.</summary>
    /// <param name="lines">Dish id and quantity, already checked for count and duplicates.</param>
    /// <param name="dishes">The requested dishes that exist, from any restaurant.</param>
    public static Order Place(
        Guid customerId,
        Restaurant restaurant,
        IReadOnlyList<(Guid DishId, int Quantity)> lines,
        IReadOnlyCollection<Dish> dishes,
        DeliveryFeeOptions fee,
        DateTimeOffset now)
    {
        if (!restaurant.IsOpen)
            throw new BusinessRuleException($"'{restaurant.Name}' is closed and is not taking orders.");

        var byId = dishes.ToDictionary(d => d.Id);
        var problems = new List<string>();

        foreach (var (dishId, _) in lines)
        {
            if (!byId.TryGetValue(dishId, out var dish))
                problems.Add($"dish '{dishId}' is not on this restaurant's menu");
            else if (dish.RestaurantId != restaurant.Id)
                problems.Add($"'{dish.Name}' belongs to another restaurant");
            else if (!dish.IsAvailable)
                problems.Add($"'{dish.Name}' is currently unavailable");
        }

        if (problems.Count > 0)
            throw new BusinessRuleException($"The order cannot be placed: {string.Join("; ", problems)}.");

        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            RestaurantId = restaurant.Id,
            Status = OrderStatus.Placed,
            PlacedAt = now,
            StatusChangedAt = now
        };

        order._items.AddRange(lines.Select(line => new OrderItem(byId[line.DishId], line.Quantity)));
        order.Subtotal = order._items.Sum(i => i.LineTotal);
        order.DeliveryFee = order.Subtotal < fee.FreeDeliveryThreshold ? fee.Amount : 0m;
        order.Total = order.Subtotal + order.DeliveryFee;
        return order;
    }

    /// <summary>Moves one step forward: Placed, Preparing, OutForDelivery, Delivered.</summary>
    public void Advance(OrderStatus target, DateTimeOffset now)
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
        if (Status != OrderStatus.Placed)
            throw new ConflictException($"Only a Placed order can be cancelled; this order is {Status}.");

        Status = OrderStatus.Cancelled;
        CancellationReason = reason;
        CancelledAt = now;
        StatusChangedAt = now;
    }
}

/// <summary>One dish on an order, with its name and price as they were at the time of ordering.</summary>
public class OrderItem
{
    private OrderItem() { }

    internal OrderItem(Dish dish, int quantity)
    {
        DishId = dish.Id;
        DishName = dish.Name;
        UnitPrice = dish.Price;
        Quantity = quantity;
        LineTotal = dish.Price * quantity;
    }

    public int Id { get; private set; }
    public Guid DishId { get; private set; }
    public string DishName { get; private set; } = "";
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
}
