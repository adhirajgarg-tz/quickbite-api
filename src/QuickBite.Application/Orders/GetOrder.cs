using QuickBite.Domain.Common;

namespace QuickBite.Application.Orders;

public class GetOrderHandler(IOrderQueries queries)
{
    public async Task<OrderResponse> HandleAsync(Guid id, CancellationToken ct) =>
        await queries.GetAsync(id, ct) ?? throw new NotFoundException("Order", id);
}
