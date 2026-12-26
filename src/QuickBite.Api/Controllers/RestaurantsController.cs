using QuickBite.Application.Restaurants;
using QuickBite.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
public class RestaurantsController(RestaurantService restaurants) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<RestaurantResponse>> Create(CreateRestaurantRequest request, CancellationToken ct)
    {
        var created = await restaurants.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet]
    public Task<PagedResult<RestaurantResponse>> List([FromQuery] RestaurantListQuery query, CancellationToken ct) =>
        restaurants.ListAsync(query, ct);

    [HttpGet("{id:guid}")]
    public Task<RestaurantDetailsResponse> Get(Guid id, CancellationToken ct) => restaurants.GetAsync(id, ct);

    [HttpPut("{id:guid}/status")]
    public Task<RestaurantResponse> SetStatus(Guid id, SetOpenStatusRequest request, CancellationToken ct) =>
        restaurants.SetOpenStatusAsync(id, request.IsOpen!.Value, ct);
}
