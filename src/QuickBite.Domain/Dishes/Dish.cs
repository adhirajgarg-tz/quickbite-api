
namespace QuickBite.Domain.Dishes;

public enum DishCategory
{
    Starter,
    MainCourse,
    Dessert,
    Beverage
}

public class Dish
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid RestaurantId { get; init; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public DishCategory Category { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsVegetarian { get; set; }
}
