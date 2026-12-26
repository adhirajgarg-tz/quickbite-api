using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Domain;

public class EntityTests
{
    [Fact] // US-01 AC2, US-04
    public void Restaurant_starts_closed_and_can_be_opened_and_closed()
    {
        var restaurant = Restaurant.Onboard("  Curry Leaf ", "Pune", DateTimeOffset.UtcNow);
        Assert.False(restaurant.IsOpen);
        Assert.Equal("Curry Leaf", restaurant.Name);

        restaurant.Open();
        Assert.True(restaurant.IsOpen);
        restaurant.Close();
        Assert.False(restaurant.IsOpen);
    }

    [Fact] // US-05 AC3, US-07
    public void New_dish_is_on_sale_and_can_be_taken_off()
    {
        var dish = Dish.Create(Guid.NewGuid(), "Dal", " ", 100, DishCategory.MainCourse);
        Assert.True(dish.IsAvailable);
        Assert.Null(dish.Description);

        dish.TakeOffSale();
        Assert.False(dish.IsAvailable);
    }

    [Theory] // US-05 AC2
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10000.01)]
    [InlineData(10.005)]
    public void Dish_cannot_have_an_invalid_price(double price) =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Dish.Create(Guid.NewGuid(), "Dal", null, (decimal)price, DishCategory.Starter));

    [Fact] // US-09 AC2
    public void Emails_that_differ_only_in_case_are_equal() =>
        Assert.Equal(Email.Create("asha@example.com"), Email.Create("  ASHA@Example.COM "));

    [Theory] // US-09 AC1
    [InlineData("a@b")]
    [InlineData("plain")]
    [InlineData("two words@example.com")]
    public void Invalid_email_is_refused(string value) => Assert.False(Email.IsValid(value));

    [Theory] // US-09 AC1
    [InlineData("9876543210", true)]
    [InlineData("987654321", false)]
    [InlineData("98765abcde", false)]
    public void Phone_number_is_ten_digits(string value, bool valid) =>
        Assert.Equal(valid, PhoneNumber.IsValid(value));
}
