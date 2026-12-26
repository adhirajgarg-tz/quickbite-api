using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuickBite.Api.Common;
using QuickBite.Api.Data;

namespace QuickBite.Api.Customers;

public class CustomerService(AppDbContext db, TimeProvider clock)
{
    public async Task<CustomerResponse> RegisterAsync(RegisterCustomerRequest request, CancellationToken ct)
    {
        var customer = new Customer
        {
            FullName = request.FullName!.Trim(),
            Email = request.Email!.Trim().ToLowerInvariant(),
            Phone = request.Phone!,
            JoinedAt = clock.GetUtcNow()
        };

        var duplicate = new ConflictException($"The email '{customer.Email}' is already registered.");
        if (await db.Customers.AnyAsync(c => c.Email == customer.Email, ct)) throw duplicate;

        db.Customers.Add(customer);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two sign-ups with the same email arrived together: the unique index stopped the second one.
            throw duplicate;
        }

        return new CustomerResponse(
            customer.Id, customer.FullName, customer.Email, customer.Phone, customer.JoinedAt);
    }
}
