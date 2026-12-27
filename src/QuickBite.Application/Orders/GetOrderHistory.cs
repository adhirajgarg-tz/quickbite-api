using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Application.Customers;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

public class OrderHistoryQuery : PageQuery
{
    public string? Status { get; init; }
}

public class OrderHistoryValidator : AbstractValidator<OrderHistoryQuery>
{
    public OrderHistoryValidator()
    {
        this.AddPagingRules();
        RuleFor(q => q.Status).OneOf(Enum.GetNames<OrderStatus>());
    }
}

public class GetOrderHistoryHandler(ICustomerRepository customers, IOrderQueries queries)
{
    public async Task<PagedResult<OrderSummaryResponse>> HandleAsync(
        Guid customerId, OrderHistoryQuery query, CancellationToken ct)
    {
        if (!await customers.ExistsAsync(customerId, ct))
            throw new NotFoundException("Customer", customerId);

        return await queries.GetHistoryAsync(customerId, query, ct);
    }
}
