using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Dishes;

namespace QuickBite.UnitTests.Application;

public class ValidatorTests
{
    [Theory] // US-05 AC1, AC2
    [InlineData(100, 500, 10000, true)]
    [InlineData(101, 0, 10, false)]
    [InlineData(10, 501, 10, false)]
    [InlineData(10, 0, 10000.01, false)]
    public void Dish_limits(int nameLength, int descriptionLength, double price, bool valid)
    {
        var request = new DishRequest(new string('a', nameLength), new string('b', descriptionLength),
            (decimal)price, nameof(DishCategory.Starter));

        Assert.Equal(valid, new DishRequestValidator().Validate(request).IsValid);
    }

    [Theory] // US-10 AC2
    [InlineData(1, 1, true)]
    [InlineData(20, 10, true)]
    [InlineData(21, 1, false)]
    [InlineData(0, 1, false)]
    [InlineData(1, 11, false)]
    public void Order_limits(int dishes, int quantity, bool valid)
    {
        var items = Enumerable.Range(0, dishes).Select(_ => new OrderLineRequest(Guid.NewGuid(), quantity)).ToList();
        var request = new PlaceOrderRequest(Guid.NewGuid(), Guid.NewGuid(), items);

        Assert.Equal(valid, new PlaceOrderValidator().Validate(request).IsValid);
    }

    [Theory] // US-16 AC1
    [InlineData(250, true)]
    [InlineData(251, false)]
    [InlineData(0, false)]
    public void Cancellation_reason_limits(int length, bool valid) =>
        Assert.Equal(valid, new CancelOrderValidator().Validate(new CancelOrderRequest(new string('a', length))).IsValid);

    [Theory] // US-02 AC2
    [InlineData("name", true)]
    [InlineData("JoinedAt", true)]
    [InlineData("city", false)]
    public void Restaurant_sort_fields(string sortBy, bool valid) =>
        Assert.Equal(valid, new ListRestaurantsValidator().Validate(new ListRestaurantsQuery { SortBy = sortBy }).IsValid);
}
