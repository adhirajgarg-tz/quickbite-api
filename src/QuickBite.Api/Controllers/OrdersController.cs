using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using QuickBite.Application.Common;
using QuickBite.Application.Orders;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api")]
public class OrdersController : ControllerBase
{
    [HttpPost("orders")]
    public async Task<ActionResult<OrderResponse>> Place(
        PlaceOrderRequest request, [FromServices] PlaceOrderHandler handler, CancellationToken ct)
    {
        var created = await handler.HandleAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet("orders/{id:guid}")]
    public Task<OrderResponse> Get(Guid id, [FromServices] GetOrderHandler handler, CancellationToken ct) =>
        handler.HandleAsync(id, ct);

    [HttpGet("customers/{customerId:guid}/orders")]
    public Task<PagedResult<OrderSummaryResponse>> History(
        Guid customerId, [FromQuery] OrderHistoryQuery query, [FromServices] GetOrderHistoryHandler handler,
        CancellationToken ct) =>
        handler.HandleAsync(customerId, query, ct);

    [HttpPut("orders/{id:guid}/status")]
    public Task<OrderResponse> Advance(
        Guid id, SetOrderStatusRequest request, [FromServices] AdvanceOrderHandler handler, CancellationToken ct) =>
        handler.HandleAsync(id, request, ct);

    [HttpPost("orders/{id:guid}/cancel")]
    public Task<OrderResponse> Cancel(
        Guid id,
        // An empty body must be a 400 "reason required" rather than a 415; the validation filter reports it.
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelOrderRequest request,
        [FromServices] CancelOrderHandler handler,
        CancellationToken ct) =>
        handler.HandleAsync(id, request, ct);
}
