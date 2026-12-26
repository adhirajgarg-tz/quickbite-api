using QuickBite.Application.Customers;
using Microsoft.AspNetCore.Mvc;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/customers")]
public class CustomersController(CustomerService customers) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Register(RegisterCustomerRequest request, CancellationToken ct)
    {
        var created = await customers.RegisterAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }
}
