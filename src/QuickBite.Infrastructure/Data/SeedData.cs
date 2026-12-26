using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Data;

/// <summary>Sample data for an empty database. The ids are fixed so the .http file can refer to them.</summary>
public static class SeedData
{
    public static readonly Guid SpiceRouteId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid DosaCornerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid PastaHouseId = Guid.Parse("33333333-3333-3333-3333-333333333333"); // closed

    public static async Task SeedAsync(AppDbContext db, TimeProvider clock, CancellationToken ct = default)
    {
        if (await db.Restaurants.AnyAsync(ct)) return;

        var now = clock.GetUtcNow();

        var spiceRoute = Restaurant.Onboard("Spice Route", "Jaipur", now.AddDays(-30), SpiceRouteId);
        var dosaCorner = Restaurant.Onboard("Dosa Corner", "Bengaluru", now.AddDays(-20), DosaCornerId);
        var pastaHouse = Restaurant.Onboard("Pasta House", "Jaipur", now.AddDays(-10), PastaHouseId);
        spiceRoute.Open();
        dosaCorner.Open();
        db.Restaurants.AddRange(spiceRoute, dosaCorner, pastaHouse);

        db.Dishes.AddRange(
            Sample("aaaaaaaa-0000-0000-0000-000000000001", SpiceRouteId, "Paneer Tikka", 220, DishCategory.Starter, true),
            Sample("aaaaaaaa-0000-0000-0000-000000000002", SpiceRouteId, "Butter Chicken", 340, DishCategory.MainCourse),
            Sample("aaaaaaaa-0000-0000-0000-000000000003", SpiceRouteId, "Gulab Jamun", 90, DishCategory.Dessert, true),
            Sample("bbbbbbbb-0000-0000-0000-000000000001", DosaCornerId, "Masala Dosa", 120, DishCategory.MainCourse, true),
            Sample("bbbbbbbb-0000-0000-0000-000000000002", DosaCornerId, "Filter Coffee", 60, DishCategory.Beverage, true),
            Sample("cccccccc-0000-0000-0000-000000000001", PastaHouseId, "Penne Arrabbiata", 280, DishCategory.MainCourse, true));

        db.Customers.AddRange(
            Customer.Register("Asha Verma", Email.Create("asha@example.com"), PhoneNumber.Create("9876543210"),
                now.AddDays(-5), Guid.Parse("dddddddd-0000-0000-0000-000000000001")),
            Customer.Register("Ravi Kumar", Email.Create("ravi@example.com"), PhoneNumber.Create("9123456780"),
                now.AddDays(-3), Guid.Parse("dddddddd-0000-0000-0000-000000000002")));

        await db.SaveChangesAsync(ct);
    }

    private static Dish Sample(
        string id, Guid restaurantId, string name, decimal price, DishCategory category, bool vegetarian = false) =>
        Dish.Create(restaurantId, name, null, price, category, vegetarian, Guid.Parse(id));
}
