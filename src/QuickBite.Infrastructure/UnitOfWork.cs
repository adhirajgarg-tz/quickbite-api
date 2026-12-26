using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Infrastructure.Data;

namespace QuickBite.Infrastructure;

/// <summary>Saves all changes together and turns database clashes into domain conflicts.</summary>
internal class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // For example, the customer cancelled while the manager was starting to prepare.
            throw new ConflictException("The record was changed by someone else. Reload it and try again.");
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
                                          { SqlState: PostgresErrorCodes.UniqueViolation } postgres)
        {
            throw new ConflictException(postgres.ConstraintName == "IX_Customers_Email"
                ? "This email is already registered."
                : "A record with the same unique value already exists.");
        }
    }
}
