using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

public class Customer : Entity
{
    public const int FullNameMaxLength = 150;

    private Customer() { }

    public string FullName { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public PhoneNumber Phone { get; private set; } = null!;
    public DateTimeOffset JoinedAt { get; private set; }

    public static Customer Register(
        string fullName, Email email, PhoneNumber phone, DateTimeOffset now, Guid? id = null) => new()
    {
        Id = id ?? NewId(),
        FullName = Guard.Text(fullName, nameof(fullName), FullNameMaxLength),
        Email = email,
        Phone = phone,
        JoinedAt = now
    };
}
