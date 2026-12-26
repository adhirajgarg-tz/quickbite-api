using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

public record SetOrderStatusRequest(OrderStatus? Status);

public class SetOrderStatusValidator : AbstractValidator<SetOrderStatusRequest>
{
    public SetOrderStatusValidator() => RuleFor(r => r.Status).NotNull().IsInEnum();
}

public class AdvanceOrderHandler(
    IOrderRepository orders,
    IOrderQueries queries,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<AdvanceOrderHandler> logger)
{
    public async Task<OrderResponse> HandleAsync(Guid id, SetOrderStatusRequest request, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct) ?? throw new NotFoundException("Order", id);
        var previous = order.Status;

        order.AdvanceTo(request.Status!.Value, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        OrderLog.StatusChanged(logger, id, previous, order.Status);

        return (await queries.GetAsync(id, ct))!;
    }
}
