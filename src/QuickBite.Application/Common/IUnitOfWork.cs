namespace QuickBite.Application.Common;

public interface IUnitOfWork
{
    /// <exception cref="Domain.Common.ConflictException">
    /// A unique value is already taken, or someone else changed the same record.
    /// </exception>
    Task SaveChangesAsync(CancellationToken ct);
}
