using System.Text.Json.Serialization;
using QuickBite.Api.ErrorHandling;
using QuickBite.Api.Filters;
using QuickBite.Application;
using QuickBite.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // interactive API docs at /scalar
}

// A fresh clone needs no manual database steps.
await app.Services.InitialiseDatabaseAsync();
await app.RunAsync();

/// <summary>Exposed so the integration tests can start the application.</summary>
public partial class Program;
