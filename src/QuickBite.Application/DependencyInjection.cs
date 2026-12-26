using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application;

/// <summary>Bound to the "DeliveryFee" configuration section.</summary>
public class DeliveryFeeOptions
{
    public decimal Amount { get; set; } = 40m;
    public decimal FreeDeliveryThreshold { get; set; } = 500m;
}

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddValidatorsFromAssembly(assembly);

        // One handler per use case, injected straight into the controller action that needs it.
        foreach (var handler in assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false }
                     && t.Name.EndsWith("Handler", StringComparison.Ordinal)))
        {
            services.AddScoped(handler);
        }

        services.AddOptions<DeliveryFeeOptions>()
            .BindConfiguration("DeliveryFee")
            .Validate(
                o => o.Amount >= 0 && o.FreeDeliveryThreshold >= 0
                     && Money.IsExact(o.Amount) && Money.IsExact(o.FreeDeliveryThreshold),
                "DeliveryFee values must be zero or more, with at most 2 decimal places.")
            .ValidateOnStart();

        services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<DeliveryFeeOptions>>().Value;
            return new DeliveryFeePolicy(options.Amount, options.FreeDeliveryThreshold);
        });

        return services;
    }
}
