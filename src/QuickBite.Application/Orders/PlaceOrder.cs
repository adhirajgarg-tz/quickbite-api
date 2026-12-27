using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Application.Dishes;
using QuickBite.Application.Restaurants;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

public record PlaceOrderRequest(Guid? CustomerId, Guid? RestaurantId, List<OrderLineRequest>? Items);

public record OrderLineRequest(Guid? DishId, int? Quantity);

public class PlaceOrderValidator : AbstractValidator<PlaceOrderRequest>
{
    public PlaceOrderValidator()
    {
        RuleFor(r => r.CustomerId).NotEmpty();
        RuleFor(r => r.RestaurantId).NotEmpty();

        RuleFor(r => r.Items)
            .NotEmpty()
            .Must(items => items is null || items.Count <= Order.MaxDishes)
            .WithMessage($"An order can have at most {Order.MaxDishes} different dishes.")
            .Must(items => items is null || items.Where(i => i?.DishId is not null).GroupBy(i => i.DishId).All(g => g.Count() == 1))
            .WithMessage("The same dish cannot appear twice; increase its quantity instead.");

        RuleForEach(r => r.Items)
            .NotNull()
            .ChildRules(item =>
            {
                item.RuleFor(i => i.DishId).NotEmpty();
                item.RuleFor(i => i.Quantity).NotNull().InclusiveBetween(Order.MinQuantity, Order.MaxQuantity);
            });
    }
}

/// <summary>Loads what the order needs, then lets the <see cref="Order"/> aggregate apply the rules.</summary>
public class PlaceOrderHandler(
    ICustomerRepository customers,
    IRestaurantRepository restaurants,
    IDishRepository dishes,
    IOrderRepository orders,
    IOrderQueries queries,
    IUnitOfWork unitOfWork,
    DeliveryFeePolicy deliveryFee,
    TimeProvider clock,
    ILogger<PlaceOrderHandler> logger)
{
    public async Task<OrderResponse> HandleAsync(PlaceOrderRequest request, CancellationToken ct)
    {
        var customerId = request.CustomerId!.Value;
        var restaurantId = request.RestaurantId!.Value;

        if (!await customers.ExistsAsync(customerId, ct))
            throw new NotFoundException("Customer", customerId);

        var restaurant = await restaurants.GetByIdAsync(restaurantId, ct)
                         ?? throw new NotFoundException("Restaurant", restaurantId);

        var requested = request.Items!.Select(i => new RequestedItem(i.DishId!.Value, i.Quantity!.Value)).ToList();
        var found = await dishes.GetByIdsAsync(requested.ConvertAll(i => i.DishId), ct); // one query

        var order = Order.Place(customerId, restaurant, requested, found, deliveryFee, clock.GetUtcNow());

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(ct);
        OrderLog.Placed(logger, order.Id, customerId, restaurantId, order.Total);

        return (await queries.GetAsync(order.Id, ct))!;
    }
}
