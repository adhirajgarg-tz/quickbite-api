using QuickBite.Domain.Restaurants;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Common;

namespace QuickBite.UnitTests;

public class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly Restaurant _restaurant = new() { Name = "Spice Route", City = "Jaipur", IsOpen = true };
    private readonly DeliveryFeeOptions _fee = new();

    private Dish Dish(decimal price, Guid? restaurantId = null, bool available = true, string name = "Dish") =>
        new() { RestaurantId = restaurantId ?? _restaurant.Id, Name = name, Price = price, IsAvailable = available };

    private Order Place(Dish dish, int quantity = 1) =>
        Order.Place(Guid.NewGuid(), _restaurant, [(dish.Id, quantity)], [dish], _fee, Now);

    [Theory] // US-10 AC8, AC9
    [InlineData("320.00", "40", "360.00")]
    [InlineData("499.99", "40", "539.99")]
    [InlineData("500.00", "0", "500.00")]
    public void Delivery_fee_follows_the_documented_examples(string price, string fee, string total)
    {
        var order = Place(Dish(decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(decimal.Parse(fee, System.Globalization.CultureInfo.InvariantCulture), order.DeliveryFee);
        Assert.Equal(decimal.Parse(total, System.Globalization.CultureInfo.InvariantCulture), order.Total);
    }

    [Fact] // US-10 AC8: values come from configuration
    public void Configured_fee_and_threshold_are_used()
    {
        _fee.Amount = 25m;
        _fee.FreeDeliveryThreshold = 1000m;

        Assert.Equal(25m, Place(Dish(600)).DeliveryFee);
    }

    [Fact] // US-10 AC7, US-06 AC2
    public void Name_and_price_are_copied_so_later_edits_do_not_change_the_order()
    {
        var dish = Dish(100, name: "Old name");
        var order = Place(dish, 3);

        dish.Name = "New name";
        dish.Price = 999;

        var item = Assert.Single(order.Items);
        Assert.Equal(("Old name", 100m, 300m), (item.DishName, item.UnitPrice, item.LineTotal));
        Assert.Equal(300m, order.Subtotal);
    }

    [Fact] // US-10 AC5
    public void Closed_restaurant_is_rejected()
    {
        _restaurant.IsOpen = false;
        var error = Assert.Throws<BusinessRuleException>(() => Place(Dish(100)));
        Assert.Contains("closed", error.Message);
    }

    [Fact] // US-10 AC6
    public void Every_problem_dish_is_named()
    {
        var foreign = Dish(100, restaurantId: Guid.NewGuid(), name: "Foreign");
        var soldOut = Dish(100, available: false, name: "SoldOut");

        var error = Assert.Throws<BusinessRuleException>(() => Order.Place(
            Guid.NewGuid(), _restaurant, [(foreign.Id, 1), (soldOut.Id, 1)], [foreign, soldOut], _fee, Now));

        Assert.Contains("Foreign", error.Message);
        Assert.Contains("SoldOut", error.Message);
    }

    [Fact] // US-13
    public void Order_moves_forward_one_step_at_a_time()
    {
        var order = Place(Dish(100));

        order.Advance(OrderStatus.Preparing, Now.AddMinutes(1));
        order.Advance(OrderStatus.OutForDelivery, Now.AddMinutes(2));
        order.Advance(OrderStatus.Delivered, Now.AddMinutes(3));

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(Now.AddMinutes(3), order.StatusChangedAt);
    }

    [Theory] // US-13 AC2
    [InlineData(OrderStatus.Placed)]
    [InlineData(OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Skipping_repeating_or_cancelling_through_advance_is_a_conflict(OrderStatus target) =>
        Assert.Throws<ConflictException>(() => Place(Dish(100)).Advance(target, Now));

    [Fact] // US-13 AC3, US-14
    public void Cancelled_is_final()
    {
        var order = Place(Dish(100));
        order.Cancel("Changed my mind", Now);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Throws<ConflictException>(() => order.Advance(OrderStatus.Preparing, Now));
        Assert.Throws<ConflictException>(() => order.Cancel("Changed my mind", Now));
    }

    [Fact] // US-14 AC2
    public void Order_being_prepared_cannot_be_cancelled()
    {
        var order = Place(Dish(100));
        order.Advance(OrderStatus.Preparing, Now);
        Assert.Throws<ConflictException>(() => order.Cancel("Changed my mind", Now));
    }
}
