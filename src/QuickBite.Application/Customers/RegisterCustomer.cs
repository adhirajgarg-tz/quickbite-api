using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

public interface ICustomerRepository
{
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    Task<bool> EmailExistsAsync(Email email, CancellationToken ct);
    void Add(Customer customer);
}

public record RegisterCustomerRequest(string? FullName, string? Email, string? Phone);

public record CustomerResponse(Guid Id, string FullName, string Email, string Phone, DateTimeOffset JoinedAt)
{
    public static CustomerResponse From(Customer c) =>
        new(c.Id, c.FullName, c.Email.Value, c.Phone.Value, c.JoinedAt);
}

public class RegisterCustomerValidator : AbstractValidator<RegisterCustomerRequest>
{
    public RegisterCustomerValidator()
    {
        RuleFor(r => r.FullName).NotEmpty().MaximumLength(Customer.FullNameMaxLength).NoNullCharacter();
        RuleFor(r => r.Email).NotEmpty().Must(Domain.Customers.Email.IsValid)
            .WithMessage("Email must be a valid address.");
        RuleFor(r => r.Phone).NotEmpty().Must(PhoneNumber.IsValid)
            .WithMessage("Phone must be exactly 10 digits.");
    }
}

public class RegisterCustomerHandler(ICustomerRepository customers, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<CustomerResponse> HandleAsync(RegisterCustomerRequest request, CancellationToken ct)
    {
        var email = Email.Create(request.Email!);

        // Gives a clear message. The unique index still protects against two sign-ups arriving together.
        if (await customers.EmailExistsAsync(email, ct))
            throw new ConflictException($"The email '{email}' is already registered.");

        var customer = Customer.Register(
            request.FullName!, email, PhoneNumber.Create(request.Phone!), clock.GetUtcNow());

        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(ct);

        return CustomerResponse.From(customer);
    }
}
