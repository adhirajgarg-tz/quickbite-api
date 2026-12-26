using FluentValidation;
using Microsoft.Extensions.Logging;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.Application.Orders;

public record CancelOrderRequest(string? Reason);

public class CancelOrderValidator : AbstractValidator<CancelOrderRequest>
{
    public CancelOrderValidator() =>
        RuleFor(r => r.Reason).NotEmpty().MaximumLength(Order.CancellationReasonMaxLength).NoNullCharacter();
}

public class CancelOrderHandler(
    IOrderRepository orders,
    IOrderQueries queries,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<CancelOrderHandler> logger)
{
    public async Task<OrderResponse> HandleAsync(Guid id, CancelOrderRequest request, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct) ?? throw new NotFoundException("Order", id);
        var previous = order.Status;

        order.Cancel(request.Reason!, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(ct);
        OrderLog.StatusChanged(logger, id, previous, order.Status);

        return (await queries.GetAsync(id, ct))!;
    }
}
