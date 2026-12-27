using QuickBite.Infrastructure.Data;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Common;
using QuickBite.Application.Restaurants;
using QuickBite.Application.Orders;
using QuickBite.Application.Dishes;
using QuickBite.Application.Customers;
using QuickBite.Application.Common;
using System.Data.Common;
using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace QuickBite.IntegrationTests;

[Collection(ApiCollection.Name)]
public class CustomerTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Register(string email, string phone = "9876543210", string name = "Test User") =>
        _client.Send(HttpMethod.Post, "/api/customers", new { fullName = name, email, phone });

    [Fact] // US-09
    public async Task Email_is_unique_regardless_of_case()
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var created = await (await Register(email)).ReadAsync<CustomerResponse>(HttpStatusCode.Created);
        Assert.NotEqual(default, created.JoinedAt);

        Assert.Equal(HttpStatusCode.Conflict, (await Register(email.ToUpperInvariant())).StatusCode);
    }

    [Fact] // US-09
    public async Task Simultaneous_sign_ups_with_one_email_give_one_success()
    {
        var email = $"race-{Guid.NewGuid():N}@example.com";

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Register(email)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory] // US-09 AC1
    [InlineData("not-an-email", "9876543210", "Name")]
    [InlineData("a@b", "9876543210", "Name")]
    [InlineData("a@example.com", "12345", "Name")]
    [InlineData("a@example.com", "98765abcde", "Name")]
    [InlineData("a@example.com", "9876543210", "")]
    public async Task Invalid_details_are_rejected(string email, string phone, string name) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Register(email, phone, name)).StatusCode);
}

[Collection(ApiCollection.Name)]
public class OrderApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private record Setup(CustomerResponse Customer, RestaurantResponse Restaurant, DishResponse Curry, DishResponse Naan);

    private async Task<T> Post<T>(string url, object body) =>
        await (await _client.Send(HttpMethod.Post, url, body)).ReadAsync<T>(HttpStatusCode.Created);

    private async Task<Setup> ArrangeAsync()
    {
        var customer = await Post<CustomerResponse>("/api/customers",
            new { fullName = "Order Tester", email = $"o-{Guid.NewGuid():N}@example.com", phone = "9000000000" });
        var restaurant = await Post<RestaurantResponse>("/api/restaurants", new { name = "Order Test", city = "Agra" });
        await _client.Send(HttpMethod.Put, $"/api/restaurants/{restaurant.Id}/status", new { isOpen = true });
        var url = $"/api/restaurants/{restaurant.Id}/dishes";
        var curry = await Post<DishResponse>(url, new { name = "Curry", price = 150, category = "MainCourse" });
        var naan = await Post<DishResponse>(url, new { name = "Naan", price = 30, category = "Starter" });
        return new Setup(customer, restaurant, curry, naan);
    }

    private static object OrderBody(Guid customerId, Guid restaurantId, params (Guid Dish, int Quantity)[] items) =>
        new { customerId, restaurantId, items = items.Select(i => new { dishId = i.Dish, quantity = i.Quantity }) };

    private Task<HttpResponseMessage> PlaceRaw(object body) => _client.Send(HttpMethod.Post, "/api/orders", body);

    private async Task<OrderResponse> PlaceAsync(Setup s) =>
        await (await PlaceRaw(OrderBody(s.Customer.Id, s.Restaurant.Id, (s.Curry.Id, 2), (s.Naan.Id, 3))))
            .ReadAsync<OrderResponse>(HttpStatusCode.Created);

    private Task<HttpResponseMessage> SetStatus(Guid orderId, string status) =>
        _client.Send(HttpMethod.Put, $"/api/orders/{orderId}/status", new { status });

    private Task<HttpResponseMessage> Cancel(Guid orderId, string? reason = "Changed my mind") =>
        _client.Send(HttpMethod.Post, $"/api/orders/{orderId}/cancel", new { reason });

    private async Task<OrderResponse> GetAsync(Guid id) =>
        await (await _client.GetAsync($"/api/orders/{id}")).ReadAsync<OrderResponse>(HttpStatusCode.OK);

    [Fact] // US-10, US-11
    public async Task Order_is_priced_and_keeps_its_prices_after_the_menu_changes()
    {
        var s = await ArrangeAsync();
        var placed = await PlaceAsync(s);

        Assert.Equal((390m, 40m, 430m), (placed.Subtotal, placed.DeliveryFee, placed.Total));
        Assert.Equal(OrderStatus.Placed, placed.Status);

        await _client.Send(HttpMethod.Put, $"/api/restaurants/{s.Restaurant.Id}/dishes/{s.Curry.Id}",
            new { name = "Renamed", price = 999, category = "MainCourse" });

        var order = await GetAsync(placed.Id);
        Assert.Equal(("Order Test", "Order Tester"), (order.RestaurantName, order.CustomerName));
        Assert.Equal(["Curry", "Naan"], order.Items.Select(i => i.DishName));
        Assert.Equal([300m, 90m], order.Items.Select(i => i.LineTotal));
        Assert.Equal(430m, order.Total);
    }

    [Fact] // US-10 AC4
    public async Task Unknown_customer_or_restaurant_is_not_found()
    {
        var s = await ArrangeAsync();
        var noCustomer = await PlaceRaw(OrderBody(Guid.NewGuid(), s.Restaurant.Id, (s.Curry.Id, 1)));
        var noRestaurant = await PlaceRaw(OrderBody(s.Customer.Id, Guid.NewGuid(), (s.Curry.Id, 1)));

        Assert.Equal(HttpStatusCode.NotFound, noCustomer.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, noRestaurant.StatusCode);
    }

    [Fact] // US-10 AC2, AC3
    public async Task Invalid_order_contents_are_rejected()
    {
        var s = await ArrangeAsync();
        var (c, r, d) = (s.Customer.Id, s.Restaurant.Id, s.Curry.Id);
        object[] bodies =
        [
            OrderBody(c, r),
            OrderBody(c, r, (d, 0)),
            OrderBody(c, r, (d, 11)),
            OrderBody(c, r, (d, 1), (d, 1)),
            OrderBody(c, r, Enumerable.Range(0, 21).Select(_ => (Guid.NewGuid(), 1)).ToArray()),
            new { customerId = c, restaurantId = r, items = new object?[] { null } },
            new { restaurantId = r }
        ];

        foreach (var body in bodies)
            Assert.Equal(HttpStatusCode.BadRequest, (await PlaceRaw(body)).StatusCode);
    }

    [Fact] // US-04 AC2, US-07 AC3, US-10 AC5, AC6
    public async Task Business_rules_block_the_order_and_say_why()
    {
        var s = await ArrangeAsync();
        var other = await ArrangeAsync();
        await _client.Send(HttpMethod.Put,
            $"/api/restaurants/{s.Restaurant.Id}/dishes/{s.Naan.Id}/availability", new { isAvailable = false });

        var badDishes = await PlaceRaw(OrderBody(s.Customer.Id, s.Restaurant.Id, (s.Naan.Id, 1), (other.Curry.Id, 1)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, badDishes.StatusCode);
        var message = await badDishes.Content.ReadAsStringAsync();
        Assert.Contains("Naan", message);
        Assert.Contains("Curry", message);

        await _client.Send(HttpMethod.Put, $"/api/restaurants/{s.Restaurant.Id}/status", new { isOpen = false });
        var closed = await PlaceRaw(OrderBody(s.Customer.Id, s.Restaurant.Id, (s.Curry.Id, 1)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, closed.StatusCode);
        Assert.Contains("closed", await closed.Content.ReadAsStringAsync());
    }

    [Fact] // US-04 AC3
    public async Task Closing_the_restaurant_does_not_affect_orders_already_placed()
    {
        var s = await ArrangeAsync();
        var order = await PlaceAsync(s);

        await _client.Send(HttpMethod.Put, $"/api/restaurants/{s.Restaurant.Id}/status", new { isOpen = false });

        var unchanged = await GetAsync(order.Id);
        Assert.Equal((OrderStatus.Placed, order.Total), (unchanged.Status, unchanged.Total));
        Assert.Equal(HttpStatusCode.OK, (await SetStatus(order.Id, "Preparing")).StatusCode);
    }

    [Fact] // US-13, US-14
    public async Task Lifecycle_is_enforced()
    {
        var order = await PlaceAsync(await ArrangeAsync());

        Assert.Equal(HttpStatusCode.Conflict, (await SetStatus(order.Id, "Delivered")).StatusCode);

        var preparing = await (await SetStatus(order.Id, "Preparing")).ReadAsync<OrderResponse>(HttpStatusCode.OK);
        Assert.True(preparing.StatusChangedAt > order.StatusChangedAt);

        var cancel = await Cancel(order.Id);
        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await SetStatus(order.Id, "OutForDelivery")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SetStatus(order.Id, "Delivered")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await SetStatus(order.Id, "Preparing")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await SetStatus(order.Id, "Eaten")).StatusCode);
    }

    [Fact] // US-14
    public async Task Placed_order_can_be_cancelled_once()
    {
        var order = await PlaceAsync(await ArrangeAsync());

        var cancelled = await (await Cancel(order.Id)).ReadAsync<OrderResponse>(HttpStatusCode.OK);

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await Cancel(order.Id)).StatusCode);
    }

    [Fact] // US-16
    public async Task Cancelling_needs_a_reason_which_is_shown_with_the_order()
    {
        var order = await PlaceAsync(await ArrangeAsync());

        foreach (var bad in new[] { null, "", "   ", new string('x', 251) })
            Assert.Equal(HttpStatusCode.BadRequest, (await Cancel(order.Id, bad)).StatusCode);
        var noBody = await _client.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.BadRequest, noBody.StatusCode);
        Assert.Equal(OrderStatus.Placed, (await GetAsync(order.Id)).Status);

        Assert.Equal(HttpStatusCode.OK, (await Cancel(order.Id, "Ordered by mistake")).StatusCode);
        var cancelled = await GetAsync(order.Id);
        Assert.Equal("Ordered by mistake", cancelled.CancellationReason);
        Assert.NotNull(cancelled.CancelledAt);
    }

    [Fact] // US-13, US-14: a cancel and a "Preparing" arriving together cannot both win
    public async Task Conflicting_status_changes_are_detected()
    {
        var placed = await PlaceAsync(await ArrangeAsync());
        using var first = factory.Services.CreateScope();
        using var second = factory.Services.CreateScope();
        var forCustomer = await first.ServiceProvider.GetRequiredService<IOrderRepository>()
            .GetByIdAsync(placed.Id, default);
        var forManager = await second.ServiceProvider.GetRequiredService<IOrderRepository>()
            .GetByIdAsync(placed.Id, default);

        forCustomer!.Cancel("Too slow", DateTimeOffset.UtcNow);
        await first.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
        forManager!.AdvanceTo(OrderStatus.Preparing, DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<ConflictException>(
            () => second.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default));
    }

    [Fact] // US-11, US-13, US-14
    public async Task Unknown_order_is_not_found()
    {
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/orders/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SetStatus(id, "Preparing")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Cancel(id)).StatusCode);
    }

    [Fact] // US-12
    public async Task History_is_newest_first_paged_and_filterable()
    {
        var s = await ArrangeAsync();
        var url = $"/api/customers/{s.Customer.Id}/orders";

        async Task<PagedResult<OrderSummaryResponse>> History(string query = "") =>
            await (await _client.GetAsync(url + query))
                .ReadAsync<PagedResult<OrderSummaryResponse>>(HttpStatusCode.OK);

        Assert.Empty((await History()).Items);

        var first = await PlaceAsync(s);
        var second = await PlaceAsync(s);
        await SetStatus(first.Id, "Preparing");

        var all = await History();
        Assert.Equal([second.Id, first.Id], all.Items.Select(o => o.Id));
        Assert.Equal(("Order Test", 2, 430m), (all.Items[0].RestaurantName, all.Items[0].DishCount, all.Items[0].Total));
        Assert.Equal(first.Id, Assert.Single((await History("?status=Preparing")).Items).Id);
        Assert.Equal(2, (await History("?pageSize=1")).TotalPages);

        var unknown = await _client.GetAsync($"/api/customers/{Guid.NewGuid()}/orders");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact] // US-11 AC3
    public async Task Viewing_an_order_does_not_query_once_per_dish()
    {
        var order = await PlaceAsync(await ArrangeAsync()); // two dishes
        var counter = new CommandCounter();
        using var counted = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(counter))));
        var client = counted.CreateClient();
        counter.Count = 0; // ignore startup queries

        var response = await client.GetAsync($"/api/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, counter.Count);
    }

    private class CommandCounter : DbCommandInterceptor
    {
        public int Count;

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref Count);
            return ValueTask.FromResult(result);
        }
    }
}
