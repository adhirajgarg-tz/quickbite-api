using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Customers;
using QuickBite.Api.Dishes;
using QuickBite.Api.Orders;
using QuickBite.Api.Restaurants;

namespace QuickBite.Api.Data;

/// <summary>Sample data for an empty database. The ids are fixed so the .http file can refer to them.</summary>
public static class SeedData
{
    public static readonly Guid SpiceRouteId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid DosaCornerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid PastaHouseId = Guid.Parse("33333333-3333-3333-3333-333333333333"); // closed

    public static readonly Guid PaneerTikkaId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    public static readonly Guid ButterChickenId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    public static readonly Guid GulabJamunId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");
    public static readonly Guid MasalaDosaId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    public static readonly Guid FilterCoffeeId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    public static readonly Guid ArrabbiataId = Guid.Parse("cccccccc-0000-0000-0000-000000000001");

    public static readonly Guid AshaId = Guid.Parse("dddddddd-0000-0000-0000-000000000001");
    public static readonly Guid RaviId = Guid.Parse("dddddddd-0000-0000-0000-000000000002");

    public static async Task SeedAsync(AppDbContext db, TimeProvider clock, CancellationToken ct = default)
    {
        if (await db.Restaurants.AnyAsync(ct)) return;

        var now = clock.GetUtcNow();
        db.Restaurants.AddRange(
            new Restaurant { Id = SpiceRouteId, Name = "Spice Route", City = "Jaipur", IsOpen = true, JoinedAt = now.AddDays(-30) },
            new Restaurant { Id = DosaCornerId, Name = "Dosa Corner", City = "Bengaluru", IsOpen = true, JoinedAt = now.AddDays(-20) },
            new Restaurant { Id = PastaHouseId, Name = "Pasta House", City = "Jaipur", IsOpen = false, JoinedAt = now.AddDays(-10) });

        db.Dishes.AddRange(
            Dish(PaneerTikkaId, SpiceRouteId, "Paneer Tikka", 220, DishCategory.Starter, vegetarian: true),
            Dish(ButterChickenId, SpiceRouteId, "Butter Chicken", 340, DishCategory.MainCourse),
            Dish(GulabJamunId, SpiceRouteId, "Gulab Jamun", 90, DishCategory.Dessert, vegetarian: true),
            Dish(MasalaDosaId, DosaCornerId, "Masala Dosa", 120, DishCategory.MainCourse, vegetarian: true),
            Dish(FilterCoffeeId, DosaCornerId, "Filter Coffee", 60, DishCategory.Beverage, vegetarian: true),
            Dish(ArrabbiataId, PastaHouseId, "Penne Arrabbiata", 280, DishCategory.MainCourse, vegetarian: true));

        db.Customers.AddRange(
            new Customer { Id = AshaId, FullName = "Asha Verma", Email = "asha@example.com", Phone = "9876543210", JoinedAt = now.AddDays(-5) },
            new Customer { Id = RaviId, FullName = "Ravi Kumar", Email = "ravi@example.com", Phone = "9123456780", JoinedAt = now.AddDays(-3) });

        await db.SaveChangesAsync(ct);
    }

    private static Dish Dish(Guid id, Guid restaurantId, string name, decimal price, DishCategory category, bool vegetarian = false) =>
        new() { Id = id, RestaurantId = restaurantId, Name = name, Price = price, Category = category, IsVegetarian = vegetarian };
}
