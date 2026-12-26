using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Common;
using QuickBite.Api.Data;
using QuickBite.Api.Customers;
using QuickBite.Api.Dishes;
using QuickBite.Api.Orders;
using QuickBite.Api.Restaurants;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("QuickBite")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RestaurantService>();
builder.Services.AddScoped<DishService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddOptions<DeliveryFeeOptions>()
    .BindConfiguration("DeliveryFee")
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

app.UseExceptionHandler();
app.MapControllers();

// A fresh clone needs no manual database steps: apply migrations, then add sample data.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await SeedData.SeedAsync(db, TimeProvider.System);
}

await app.RunAsync();

/// <summary>Exposed so the integration tests can start the application.</summary>
public partial class Program;
