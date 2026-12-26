using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;

namespace QuickBite.Domain.Orders;

/// <summary>What a customer asks for: a dish and how many.</summary>
public record RequestedItem(Guid DishId, int Quantity);

/// <summary>
/// Part of the <see cref="Order"/> aggregate. It keeps the dish's name and price as they were at the time
/// of ordering, and only an order can create it.
/// </summary>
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
    public string DishName { get; private set; } = null!;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
}
