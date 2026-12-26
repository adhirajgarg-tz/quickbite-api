using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using QuickBite.Api.Common;

namespace QuickBite.Api.Orders;

[ApiController]
[Route("api")]
public class OrdersController(OrderService orders) : ControllerBase
{
    [HttpPost("orders")]
    public async Task<ActionResult<OrderResponse>> Place(PlaceOrderRequest request, CancellationToken ct)
    {
        var created = await orders.PlaceAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet("orders/{id:guid}")]
    public Task<OrderResponse> Get(Guid id, CancellationToken ct) => orders.GetAsync(id, ct);

    [HttpGet("customers/{customerId:guid}/orders")]
    public Task<PagedResult<OrderSummaryResponse>> History(
        Guid customerId, [FromQuery] OrderHistoryQuery query, CancellationToken ct) =>
        orders.GetHistoryAsync(customerId, query, ct);

    [HttpPut("orders/{id:guid}/status")]
    public Task<OrderResponse> Advance(Guid id, SetOrderStatusRequest request, CancellationToken ct) =>
        orders.AdvanceAsync(id, request.Status!.Value, ct);

    [HttpPost("orders/{id:guid}/cancel")]
    public async Task<ActionResult<OrderResponse>> Cancel(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelOrderRequest? request,
        CancellationToken ct)
    {
        if (request is null)
        {
            ModelState.AddModelError(nameof(CancelOrderRequest.Reason), "A cancellation reason is required.");
            return ValidationProblem(ModelState);
        }

        return await orders.CancelAsync(id, request.Reason!, ct);
    }
}
