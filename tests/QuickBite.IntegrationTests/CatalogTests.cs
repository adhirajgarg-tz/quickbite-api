using QuickBite.Domain.Dishes;
using QuickBite.Application.Restaurants;
using QuickBite.Application.Dishes;
using QuickBite.Application.Common;
using System.Net;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class RestaurantTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<RestaurantResponse> CreateAsync(string city, string name = "Test Kitchen") =>
        await (await _client.Send(HttpMethod.Post, "/api/restaurants", new { name, city }))
            .ReadAsync<RestaurantResponse>(HttpStatusCode.Created);

    private static string NewCity() => $"City-{Guid.NewGuid():N}";

    [Fact] // US-01
    public async Task New_restaurant_starts_closed_and_can_be_fetched()
    {
        var response = await _client.Send(HttpMethod.Post, "/api/restaurants", new { name = "Curry Leaf", city = "Pune" });
        var created = await response.ReadAsync<RestaurantResponse>(HttpStatusCode.Created);

        Assert.False(created.IsOpen);
        Assert.NotEqual(default, created.JoinedAt);
        var details = await (await _client.GetAsync(response.Headers.Location))
            .ReadAsync<RestaurantDetailsResponse>(HttpStatusCode.OK);
        Assert.Equal("Curry Leaf", details.Name);
        Assert.Equal(0, details.AvailableDishCount);
    }

    [Theory] // US-01
    [InlineData("", "Pune")]
    [InlineData("Name", "")]
    [InlineData(null, "Pune")]
    public async Task Missing_fields_are_rejected(string? name, string city)
    {
        var response = await _client.Send(HttpMethod.Post, "/api/restaurants", new { name, city });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // US-01
    public async Task Name_over_100_characters_is_rejected()
    {
        var response = await _client.Send(HttpMethod.Post, "/api/restaurants",
            new { name = new string('a', 101), city = "Pune" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // US-02, US-04
    public async Task List_filters_sorts_and_pages()
    {
        var city = NewCity();
        await CreateAsync(city, "Bravo");
        var alpha = await CreateAsync(city, "Alpha");
        await CreateAsync(city, "Charlie");

        var page = await (await _client.GetAsync($"/api/restaurants?city={city.ToUpper()}&sortOrder=desc&pageSize=2"))
            .ReadAsync<PagedResult<RestaurantResponse>>(HttpStatusCode.OK);
        Assert.Equal(["Charlie", "Bravo"], page.Items.Select(r => r.Name));
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);

        await _client.Send(HttpMethod.Put, $"/api/restaurants/{alpha.Id}/status", new { isOpen = true });
        var open = await (await _client.GetAsync($"/api/restaurants?city={city}&openOnly=true"))
            .ReadAsync<PagedResult<RestaurantResponse>>(HttpStatusCode.OK);
        Assert.Equal("Alpha", Assert.Single(open.Items).Name);
    }

    [Theory] // US-02
    [InlineData("sortBy=city")]
    [InlineData("sortOrder=sideways")]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    public async Task Bad_list_parameters_are_rejected(string query)
    {
        var response = await _client.GetAsync($"/api/restaurants?{query}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // US-03, US-04
    public async Task Unknown_restaurant_is_not_found()
    {
        var url = $"/api/restaurants/{Guid.NewGuid()}";
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
        var status = await _client.Send(HttpMethod.Put, $"{url}/status", new { isOpen = true });
        Assert.Equal(HttpStatusCode.NotFound, status.StatusCode);
    }
}

[Collection(ApiCollection.Name)]
public class DishTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> NewMenuUrlAsync()
    {
        var restaurant = await (await _client.Send(HttpMethod.Post, "/api/restaurants",
                new { name = "Menu Test", city = "Delhi" }))
            .ReadAsync<RestaurantResponse>(HttpStatusCode.Created);
        return $"/api/restaurants/{restaurant.Id}/dishes";
    }

    private async Task<DishResponse> AddAsync(string url, string name, decimal price, string category = "MainCourse") =>
        await (await _client.Send(HttpMethod.Post, url, new { name, price, category }))
            .ReadAsync<DishResponse>(HttpStatusCode.Created);

    [Fact] // US-05, US-06, US-07
    public async Task Dish_can_be_added_edited_and_taken_off_sale()
    {
        var url = await NewMenuUrlAsync();
        var dish = await AddAsync(url, "Dal", 180);
        Assert.True(dish.IsAvailable);

        var edited = await (await _client.Send(HttpMethod.Put, $"{url}/{dish.Id}",
                new { name = "Dal Makhani", description = "Slow cooked", price = 210.50m, category = "MainCourse" }))
            .ReadAsync<DishResponse>(HttpStatusCode.OK);
        Assert.Equal(210.50m, edited.Price);

        var off = await (await _client.Send(HttpMethod.Put, $"{url}/{dish.Id}/availability", new { isAvailable = false }))
            .ReadAsync<DishResponse>(HttpStatusCode.OK);
        Assert.False(off.IsAvailable);
    }

    [Theory] // US-05
    [InlineData("X", 0, "Starter")]
    [InlineData("X", 10000.01, "Starter")]
    [InlineData("X", 10.005, "Starter")]
    [InlineData("X", 100, "Soup")]
    [InlineData("", 100, "Starter")]
    public async Task Invalid_dish_is_rejected(string name, double price, string category)
    {
        var url = await NewMenuUrlAsync();
        var response = await _client.Send(HttpMethod.Post, url, new { name, price = (decimal)price, category });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact] // US-06
    public async Task Editing_a_dish_that_does_not_exist_is_not_found()
    {
        var url = await NewMenuUrlAsync();
        var elsewhere = await AddAsync(await NewMenuUrlAsync(), "Elsewhere", 100);
        var body = new { name = "Changed", price = 50, category = "Starter" };

        var unknown = await _client.Send(HttpMethod.Put, $"{url}/{Guid.NewGuid()}", body);
        var otherRestaurants = await _client.Send(HttpMethod.Put, $"{url}/{elsewhere.Id}", body);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otherRestaurants.StatusCode);
    }

    [Fact] // US-07
    public async Task Changing_availability_of_an_unknown_dish_is_not_found()
    {
        var url = await NewMenuUrlAsync();

        var response = await _client.Send(HttpMethod.Put, $"{url}/{Guid.NewGuid()}/availability", new { isAvailable = false });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact] // US-04, US-07
    public async Task Leaving_out_the_open_or_available_flag_is_a_bad_request()
    {
        var url = await NewMenuUrlAsync();
        var dish = await AddAsync(url, "Dal", 100);
        var restaurantUrl = url[..^"/dishes".Length];

        var open = await _client.Send(HttpMethod.Put, $"{restaurantUrl}/status", new { });
        var available = await _client.Send(HttpMethod.Put, $"{url}/{dish.Id}/availability", new { });

        Assert.Equal(HttpStatusCode.BadRequest, open.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, available.StatusCode);
    }

    [Fact] // US-05, US-08
    public async Task Unknown_restaurant_is_not_found()
    {
        var url = $"/api/restaurants/{Guid.NewGuid()}/dishes";
        var add = await _client.Send(HttpMethod.Post, url, new { name = "X", price = 10, category = "Dessert" });
        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
    }

    [Fact] // US-08
    public async Task Menu_filters_sorts_and_pages()
    {
        var url = await NewMenuUrlAsync();
        await AddAsync(url, "Kulfi", 90, "Dessert");
        await AddAsync(url, "Biryani", 300);
        var thali = await AddAsync(url, "Thali", 200);
        await _client.Send(HttpMethod.Put, $"{url}/{thali.Id}/availability", new { isAvailable = false });

        async Task<string[]> Names(string query) =>
            (await (await _client.GetAsync($"{url}?{query}")).ReadAsync<PagedResult<DishResponse>>(HttpStatusCode.OK))
            .Items.Select(d => d.Name).ToArray();

        Assert.Equal(["Biryani", "Thali", "Kulfi"], await Names("sortBy=price&sortOrder=desc"));
        Assert.Equal(["Kulfi"], await Names("category=Dessert"));
        Assert.Equal(["Kulfi", "Thali"], await Names("maxPrice=200"));
        Assert.Equal(["Biryani", "Kulfi"], await Names("availableOnly=true"));
        Assert.Equal(["Thali"], await Names("page=2&pageSize=2"));
    }

    [Fact] // US-08
    public async Task Unsupported_sort_field_is_rejected()
    {
        var url = await NewMenuUrlAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync($"{url}?sortBy=category")).StatusCode);
    }
}

[Collection(ApiCollection.Name)]
public class VegetarianDishTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact] // US-15
    public async Task Dishes_can_be_marked_and_filtered_as_vegetarian()
    {
        var restaurant = await (await _client.Send(HttpMethod.Post, "/api/restaurants",
                new { name = "Veg Test", city = "Surat" }))
            .ReadAsync<RestaurantResponse>(HttpStatusCode.Created);
        var url = $"/api/restaurants/{restaurant.Id}/dishes";

        async Task<DishResponse> Add(object body) =>
            await (await _client.Send(HttpMethod.Post, url, body)).ReadAsync<DishResponse>(HttpStatusCode.Created);

        var paneer = await Add(new { name = "Paneer", price = 100, category = "Starter", isVegetarian = true });
        var chicken = await Add(new { name = "Chicken", price = 200, category = "Starter" });
        Assert.True(paneer.IsVegetarian);
        Assert.False(chicken.IsVegetarian);

        var filtered = await (await _client.GetAsync($"{url}?vegetarianOnly=true"))
            .ReadAsync<PagedResult<DishResponse>>(HttpStatusCode.OK);
        Assert.Equal("Paneer", Assert.Single(filtered.Items).Name);

        // An edit that leaves the flag out keeps it.
        var edited = await (await _client.Send(HttpMethod.Put, $"{url}/{paneer.Id}",
                new { name = "Paneer Tikka", price = 120, category = "Starter" }))
            .ReadAsync<DishResponse>(HttpStatusCode.OK);
        Assert.True(edited.IsVegetarian);
    }
}
