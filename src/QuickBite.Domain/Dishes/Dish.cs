using QuickBite.Domain.Common;

namespace QuickBite.Domain.Dishes;

/// <summary>Its own aggregate: it refers to its restaurant by id only. Dishes are never deleted.</summary>
public class Dish : Entity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const decimal MaxPrice = 10_000m;

    private Dish() { }

    public Guid RestaurantId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public DishCategory Category { get; private set; }
    public bool IsAvailable { get; private set; }
    public bool IsVegetarian { get; private set; }

    public static bool IsValidPrice(decimal price) => price is > 0 and <= MaxPrice && Money.IsExact(price);

    public static Dish Create(
        Guid restaurantId, string name, string? description, decimal price, DishCategory category,
        bool isVegetarian = false, Guid? id = null)
    {
        var dish = new Dish { Id = id ?? NewId(), RestaurantId = restaurantId, IsAvailable = true };
        dish.Update(name, description, price, category, isVegetarian);
        return dish;
    }

    public void Update(string name, string? description, decimal price, DishCategory category, bool isVegetarian)
    {
        if (!IsValidPrice(price)) throw new ArgumentOutOfRangeException(nameof(price), price, "Invalid price.");

        Name = Guard.Text(name, nameof(name), NameMaxLength);
        Description = Guard.OptionalText(description, nameof(description), DescriptionMaxLength);
        Price = price;
        Category = category;
        IsVegetarian = isVegetarian;
    }

    public void PutOnSale() => IsAvailable = true;

    public void TakeOffSale() => IsAvailable = false;
}
