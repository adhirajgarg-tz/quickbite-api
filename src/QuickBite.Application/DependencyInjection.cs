using Microsoft.Extensions.DependencyInjection;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Orders;

namespace QuickBite.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<RestaurantService>();
        services.AddScoped<DishService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<OrderService>();
        services.AddOptions<DeliveryFeeOptions>()
            .BindConfiguration("DeliveryFee")
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
