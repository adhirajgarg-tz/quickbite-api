using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Dishes;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants/{restaurantId:guid}/dishes")]
public class DishesController : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<DishResponse>> GetMenu(
        Guid restaurantId, [FromQuery] GetMenuQuery query, [FromServices] GetMenuHandler handler,
        CancellationToken ct) =>
        handler.HandleAsync(restaurantId, query, ct);

    [HttpPost]
    public async Task<ActionResult<DishResponse>> Add(
        Guid restaurantId, DishRequest request, [FromServices] AddDishHandler handler, CancellationToken ct)
    {
        var created = await handler.HandleAsync(restaurantId, request, ct);
        return CreatedAtAction(nameof(GetMenu), new { restaurantId }, created);
    }

    [HttpPut("{dishId:guid}")]
    public Task<DishResponse> Edit(
        Guid restaurantId, Guid dishId, DishRequest request, [FromServices] EditDishHandler handler,
        CancellationToken ct) =>
        handler.HandleAsync(restaurantId, dishId, request, ct);

    [HttpPut("{dishId:guid}/availability")]
    public Task<DishResponse> SetAvailability(
        Guid restaurantId, Guid dishId, SetAvailabilityRequest request,
        [FromServices] SetAvailabilityHandler handler, CancellationToken ct) =>
        handler.HandleAsync(restaurantId, dishId, request, ct);
}
