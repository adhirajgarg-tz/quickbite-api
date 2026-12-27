using Microsoft.EntityFrameworkCore;
using QuickBite.Domain.Orders;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;
using QuickBite.Infrastructure.Data;

namespace QuickBite.Infrastructure.Queries;

internal class OrderQueries(AppDbContext db) : IOrderQueries
{
    /// <summary>The whole order, with its items and both names, in one query.</summary>
    public Task<OrderResponse?> GetAsync(Guid id, CancellationToken ct) =>
        db.Orders
            .AsNoTracking()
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
            .SingleOrDefaultAsync(ct);

    public Task<PagedResult<OrderSummaryResponse>> GetHistoryAsync(
        Guid customerId, OrderHistoryQuery query, CancellationToken ct)
    {
        var orders = db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);
        if (!string.IsNullOrEmpty(query.Status))
        {
            var status = Enum.Parse<OrderStatus>(query.Status, ignoreCase: true);
            orders = orders.Where(o => o.Status == status);
        }


        return orders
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
}
