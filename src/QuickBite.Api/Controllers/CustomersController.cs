using Microsoft.AspNetCore.Mvc;
using QuickBite.Application.Customers;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Register(
        RegisterCustomerRequest request, [FromServices] RegisterCustomerHandler handler, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await handler.HandleAsync(request, ct));
}
