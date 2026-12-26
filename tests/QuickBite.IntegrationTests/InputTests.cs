using System.Net;

namespace QuickBite.IntegrationTests;

/// <summary>PostgreSQL cannot store the null character, so it must be rejected as bad input, not fail with 500.</summary>
[Collection(ApiCollection.Name)]
public class NullCharacterTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Null_characters_in_text_are_a_bad_request()
    {
        const string bad = "a\0b";
        var restaurant = await _client.Send(HttpMethod.Post, "/api/restaurants", new { name = bad, city = "Pune" });
        var city = await _client.Send(HttpMethod.Post, "/api/restaurants", new { name = "Name", city = bad });
        var filter = await _client.GetAsync("/api/restaurants?city=a%00b");
        var dish = await _client.Send(HttpMethod.Post, "/api/restaurants/11111111-1111-1111-1111-111111111111/dishes",
            new { name = "Name", description = bad, price = 10, category = "Starter" });
        var customer = await _client.Send(HttpMethod.Post, "/api/customers",
            new { fullName = bad, email = "nul@example.com", phone = "9000000000" });
        var cancel = await _client.Send(HttpMethod.Post, $"/api/orders/{Guid.NewGuid()}/cancel", new { reason = bad });

        Assert.All(new[] { restaurant, city, filter, dish, customer, cancel },
            response => Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode));
    }
}
