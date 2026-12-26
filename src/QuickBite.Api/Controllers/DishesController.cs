using QuickBite.Application.Dishes;
using QuickBite.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants/{restaurantId:guid}/dishes")]
public class DishesController(DishService dishes) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<DishResponse>> GetMenu(
        Guid restaurantId, [FromQuery] MenuQuery query, CancellationToken ct) =>
        dishes.GetMenuAsync(restaurantId, query, ct);

    [HttpPost]
    public async Task<ActionResult<DishResponse>> Add(Guid restaurantId, DishRequest request, CancellationToken ct)
    {
        var created = await dishes.AddAsync(restaurantId, request, ct);
        return CreatedAtAction(nameof(GetMenu), new { restaurantId }, created);
    }

    [HttpPut("{dishId:guid}")]
    public Task<DishResponse> Edit(Guid restaurantId, Guid dishId, DishRequest request, CancellationToken ct) =>
        dishes.EditAsync(restaurantId, dishId, request, ct);

    [HttpPut("{dishId:guid}/availability")]
    public Task<DishResponse> SetAvailability(
        Guid restaurantId, Guid dishId, SetAvailabilityRequest request, CancellationToken ct) =>
        dishes.SetAvailabilityAsync(restaurantId, dishId, request.IsAvailable!.Value, ct);
}
