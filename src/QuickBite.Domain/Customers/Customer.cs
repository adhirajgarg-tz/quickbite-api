
namespace QuickBite.Domain.Customers;

public class Customer
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string FullName { get; init; }

    /// <summary>Stored in lower case, so the unique index ignores letter case.</summary>
    public required string Email { get; init; }

    public required string Phone { get; init; }
    public DateTimeOffset JoinedAt { get; init; }
}
