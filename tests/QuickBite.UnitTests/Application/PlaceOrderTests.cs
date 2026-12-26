using Microsoft.Extensions.Logging.Abstractions;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Orders;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.UnitTests.Application;

/// <summary>The use case is tested with in-memory stand-ins: no database, because it depends on interfaces.</summary>
public class PlaceOrderTests
{
    private readonly FakeStore _store = new();
    private readonly Restaurant _restaurant = Restaurant.Onboard("Spice Route", "Jaipur", DateTimeOffset.UtcNow);
    private readonly Dish _dish;

    public PlaceOrderTests()
    {
        _restaurant.Open();
        _dish = Dish.Create(_restaurant.Id, "Dal", null, 100, DishCategory.MainCourse);
        _store.Restaurant = _restaurant;
        _store.Dishes.Add(_dish);
    }

    private Task<OrderResponse> PlaceAsync(Guid restaurantId) =>
        new PlaceOrderHandler(_store, _store, _store, _store, _store, _store,
                new DeliveryFeePolicy(40, 500), TimeProvider.System, NullLogger<PlaceOrderHandler>.Instance)
            .HandleAsync(new(Guid.NewGuid(), restaurantId, [new(_dish.Id, 2)]), CancellationToken.None);

    [Fact] // US-10
    public async Task Valid_order_is_priced_and_saved_once()
    {
        await PlaceAsync(_restaurant.Id);

        Assert.Equal(240m, Assert.Single(_store.Orders).Total);
        Assert.Equal(1, _store.Saves);
    }

    [Fact] // US-10 AC4
    public async Task Unknown_restaurant_is_not_found_and_nothing_is_saved()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => PlaceAsync(Guid.NewGuid()));
        Assert.Equal(0, _store.Saves);
    }

    [Fact] // US-10 AC5
    public async Task Rejected_order_is_never_saved()
    {
        _restaurant.Close();

        await Assert.ThrowsAsync<BusinessRuleException>(() => PlaceAsync(_restaurant.Id));
        Assert.Empty(_store.Orders);
        Assert.Equal(0, _store.Saves);
    }

    private class FakeStore : ICustomerRepository, IRestaurantRepository, IDishRepository, IOrderRepository,
        IOrderQueries, IUnitOfWork
    {
        public Restaurant? Restaurant;
        public List<Dish> Dishes { get; } = [];
        public List<Order> Orders { get; } = [];
        public int Saves;

        Task<bool> ICustomerRepository.ExistsAsync(Guid id, CancellationToken ct) => Task.FromResult(true);
        Task<bool> ICustomerRepository.EmailExistsAsync(Email email, CancellationToken ct) => Task.FromResult(false);
        void ICustomerRepository.Add(Customer customer) { }

        Task<Restaurant?> IRestaurantRepository.GetByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Restaurant?.Id == id ? Restaurant : null);
        Task<bool> IRestaurantRepository.ExistsAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Restaurant?.Id == id);
        void IRestaurantRepository.Add(Restaurant restaurant) => Restaurant = restaurant;

        Task<Dish?> IDishRepository.GetAsync(Guid restaurantId, Guid dishId, CancellationToken ct) =>
            Task.FromResult(Dishes.Find(d => d.Id == dishId));
        Task<IReadOnlyList<Dish>> IDishRepository.GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Dish>>(Dishes.Where(d => ids.Contains(d.Id)).ToList());
        void IDishRepository.Add(Dish dish) => Dishes.Add(dish);

        Task<Order?> IOrderRepository.GetByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Orders.Find(o => o.Id == id));
        void IOrderRepository.Add(Order order) => Orders.Add(order);

        Task<OrderResponse?> IOrderQueries.GetAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<OrderResponse?>(new(id, OrderStatus.Placed, Guid.Empty, "", Guid.Empty, "",
                default, default, [], 0, 0, 0, null, null));
        Task<PagedResult<OrderSummaryResponse>> IOrderQueries.GetHistoryAsync(
            Guid customerId, OrderHistoryQuery query, CancellationToken ct) => throw new NotSupportedException();

        Task IUnitOfWork.SaveChangesAsync(CancellationToken ct)
        {
            Saves++;
            return Task.CompletedTask;
        }
    }
}
