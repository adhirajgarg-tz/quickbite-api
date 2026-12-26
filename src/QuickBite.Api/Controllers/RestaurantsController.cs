using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Common;
using QuickBite.Application.Restaurants;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
public class RestaurantsController : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<RestaurantResponse>> Create(
        CreateRestaurantRequest request, [FromServices] CreateRestaurantHandler handler, CancellationToken ct)
    {
        var created = await handler.HandleAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet]
    public Task<PagedResult<RestaurantResponse>> List(
        [FromQuery] ListRestaurantsQuery query, [FromServices] ListRestaurantsHandler handler, CancellationToken ct) =>
        handler.HandleAsync(query, ct);

    [HttpGet("{id:guid}")]
    public Task<RestaurantDetailsResponse> Get(
        Guid id, [FromServices] GetRestaurantHandler handler, CancellationToken ct) =>
        handler.HandleAsync(id, ct);

    [HttpPut("{id:guid}/status")]
    public Task<RestaurantResponse> SetStatus(
        Guid id, SetOpenStatusRequest request, [FromServices] SetOpenStatusHandler handler, CancellationToken ct) =>
        handler.HandleAsync(id, request, ct);
}
