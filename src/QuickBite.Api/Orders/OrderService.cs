using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuickBite.Api.Common;
using QuickBite.Api.Data;

namespace QuickBite.Api.Orders;

public class OrderService(
    AppDbContext db,
    TimeProvider clock,
    IOptions<DeliveryFeeOptions> deliveryFee,
    ILogger<OrderService> logger)
{
    public async Task<OrderResponse> PlaceAsync(PlaceOrderRequest request, CancellationToken ct)
    {
        var customerId = request.CustomerId!.Value;
        var restaurantId = request.RestaurantId!.Value;

        if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct))
            throw new NotFoundException("Customer", customerId);

        var restaurant = await db.Restaurants.FindAsync([restaurantId], ct)
                         ?? throw new NotFoundException("Restaurant", restaurantId);

        var lines = request.Items!.Select(i => (i.DishId!.Value, i.Quantity!.Value)).ToList();
        var dishIds = lines.Select(l => l.Item1).ToList();
        var dishes = await db.Dishes.Where(d => dishIds.Contains(d.Id)).ToListAsync(ct); // one query

        var order = Order.Place(customerId, restaurant, lines, dishes, deliveryFee.Value, clock.GetUtcNow());

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId} for {Total}",
            order.Id, customerId, restaurantId, order.Total);

        return await GetAsync(order.Id, ct);
    }

    /// <summary>The whole order, with its items and both names, is read without a query per dish.</summary>
    public async Task<OrderResponse> GetAsync(Guid id, CancellationToken ct) =>
        await db.Orders
            .Where(o => o.Id == id)
            .Select(o => new OrderResponse(
                o.Id,
                o.Status,
                o.RestaurantId,
                db.Restaurants.Where(r => r.Id == o.RestaurantId).Select(r => r.Name).First(),
                o.CustomerId,
                db.Customers.Where(c => c.Id == o.CustomerId).Select(c => c.FullName).First(),
                o.PlacedAt,
                o.StatusChangedAt,
                o.Items.OrderBy(i => i.Id)
                    .Select(i => new OrderItemResponse(i.DishId, i.DishName, i.UnitPrice, i.Quantity, i.LineTotal))
                    .ToList(),
                o.Subtotal,
                o.DeliveryFee,
                o.Total,
                o.CancellationReason,
                o.CancelledAt))
            .SingleOrDefaultAsync(ct)
        ?? throw new NotFoundException("Order", id);

    public async Task<PagedResult<OrderSummaryResponse>> GetHistoryAsync(
        Guid customerId, OrderHistoryQuery query, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct))
            throw new NotFoundException("Customer", customerId);

        var orders = db.Orders.Where(o => o.CustomerId == customerId);
        if (query.Status is { } status) orders = orders.Where(o => o.Status == status);

        return await orders
            .OrderByDescending(o => o.PlacedAt)
            .ThenByDescending(o => o.Id)
            .Select(o => new OrderSummaryResponse(
                o.Id,
                db.Restaurants.Where(r => r.Id == o.RestaurantId).Select(r => r.Name).First(),
                o.Items.Count,
                o.Total,
                o.Status,
                o.PlacedAt))
            .ToPagedResultAsync(query, ct);
    }

    public Task<OrderResponse> AdvanceAsync(Guid id, OrderStatus target, CancellationToken ct) =>
        ChangeStatusAsync(id, order => order.Advance(target, clock.GetUtcNow()), ct);

    public Task<OrderResponse> CancelAsync(Guid id, string reason, CancellationToken ct) =>
        ChangeStatusAsync(id, order => order.Cancel(reason.Trim(), clock.GetUtcNow()), ct);

    private async Task<OrderResponse> ChangeStatusAsync(Guid id, Action<Order> change, CancellationToken ct)
    {
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == id, ct)
                    ?? throw new NotFoundException("Order", id);

        var previous = order.Status;
        change(order);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // For example, the customer cancelled while the manager was starting to prepare.
            throw new ConflictException("The order was changed by someone else. Reload it and try again.");
        }

        logger.LogInformation("Order {OrderId} status changed from {PreviousStatus} to {NewStatus}",
            order.Id, previous, order.Status);

        return await GetAsync(id, ct);
    }
}
