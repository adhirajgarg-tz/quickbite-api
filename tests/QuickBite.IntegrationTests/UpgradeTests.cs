using QuickBite.Infrastructure.Data;
using QuickBite.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Testcontainers.PostgreSql;

namespace QuickBite.IntegrationTests;

/// <summary>Sprint 2 treats Sprint 1 as live: its database must be upgraded with no data lost.</summary>
public class UpgradeTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public Task InitializeAsync() => _database.StartAsync();

    public Task DisposeAsync() => _database.DisposeAsync().AsTask();

    [Fact] // US-15 AC2, US-16 AC4
    public async Task Sprint_1_data_survives_the_upgrade()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_database.GetConnectionString()).Options;
        await using var db = new AppDbContext(options);
        await db.GetService<IMigrator>().MigrateAsync("AddCustomersAndOrders"); // the last Sprint 1 migration

        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Restaurants" ("Id","Name","City","IsOpen","JoinedAt")
            VALUES ('00000000-0000-0000-0000-000000000001','Old Place','Jaipur',TRUE,now());
            INSERT INTO "Dishes" ("Id","RestaurantId","Name","Price","Category","IsAvailable")
            VALUES ('00000000-0000-0000-0000-000000000002','00000000-0000-0000-0000-000000000001','Old Dish',100,'Starter',TRUE);
            INSERT INTO "Customers" ("Id","FullName","Email","Phone","JoinedAt")
            VALUES ('00000000-0000-0000-0000-000000000003','Old Customer','old@example.com','9000000000',now());
            INSERT INTO "Orders" ("Id","CustomerId","RestaurantId","Status","Subtotal","DeliveryFee","Total","PlacedAt","StatusChangedAt")
            VALUES ('00000000-0000-0000-0000-000000000004','00000000-0000-0000-0000-000000000003',
                    '00000000-0000-0000-0000-000000000001','Cancelled',100,40,140,now(),now());
            """);

        await db.Database.MigrateAsync();

        var dish = await db.Dishes.SingleAsync();
        Assert.Equal(("Old Dish", 100m, false), (dish.Name, dish.Price, dish.IsVegetarian));

        var order = await db.Orders.SingleAsync();
        Assert.Equal((OrderStatus.Cancelled, 140m), (order.Status, order.Total));
        Assert.Null(order.CancellationReason);
        Assert.Null(order.CancelledAt);
    }
}
