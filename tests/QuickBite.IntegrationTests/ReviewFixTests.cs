using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class EdgeCaseTests(ApiFactory factory)
{
    private const string SeededMenu = "/api/restaurants/11111111-1111-1111-1111-111111111111/dishes";
    private readonly HttpClient _client = factory.CreateClient();

    [Fact] // the brief sets no length limit on a city, so a long one must be stored, not fail
    public async Task Very_long_city_is_accepted()
    {
        var city = Convert.ToHexString(RandomNumberGenerator.GetBytes(3000));

        var response = await _client.Send(HttpMethod.Post, "/api/restaurants", new { name = "Long City", city });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(SeededMenu + "?category=MainCourse,Dessert")]
    [InlineData("/api/customers/dddddddd-0000-0000-0000-000000000001/orders?status=Preparing,OutForDelivery")]
    public async Task Combined_enum_values_in_a_filter_are_rejected(string url) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync(url)).StatusCode);

    [Fact]
    public async Task Combined_enum_values_in_a_body_are_rejected()
    {
        var dish = await _client.Send(HttpMethod.Post, SeededMenu,
            new { name = "Mixed", price = 10, category = "MainCourse, Dessert" });
        var status = await _client.Send(HttpMethod.Put, $"/api/orders/{Guid.NewGuid()}/status",
            new { status = "Preparing, OutForDelivery" });

        Assert.Equal(HttpStatusCode.BadRequest, dish.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, status.StatusCode);
    }

    [Fact]
    public async Task Lines_without_a_dish_id_are_not_reported_as_duplicates()
    {
        var response = await _client.Send(HttpMethod.Post, "/api/orders", new
        {
            customerId = Guid.NewGuid(),
            restaurantId = Guid.NewGuid(),
            items = new[] { new { quantity = 1 }, new { quantity = 2 } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("twice", await response.Content.ReadAsStringAsync());
    }

    [Fact] // the web server's own errors, such as a body that is too large, keep their status
    public async Task Request_errors_from_the_server_are_not_reported_as_500()
    {
        using var scope = factory.Services.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        await factory.Services.GetServices<IExceptionHandler>().Single().TryHandleAsync(
            context, new BadHttpRequestException("Request body too large.", 413), default);

        Assert.Equal(413, context.Response.StatusCode);
    }
}
