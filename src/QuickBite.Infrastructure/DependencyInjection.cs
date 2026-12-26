using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Infrastructure.Data;
using QuickBite.Infrastructure.Queries;
using QuickBite.Infrastructure.Repositories;

namespace QuickBite.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("QuickBite")));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IRestaurantRepository, RestaurantRepository>();
        services.AddScoped<IDishRepository, DishRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();

        services.AddScoped<IRestaurantQueries, RestaurantQueries>();
        services.AddScoped<IDishQueries, DishQueries>();
        services.AddScoped<IOrderQueries, OrderQueries>();
        return services;
    }

    /// <summary>Applies pending migrations and adds sample data to an empty database.</summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await SeedData.SeedAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
    }
}
