using QuickBite.Application.Common;
using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Customers;

public class RegisterCustomerRequest
{
    [Required, MaxLength(150)]
    [NoNullCharacter]
    public string? FullName { get; init; }

    [Required, MaxLength(254)]
    [RegularExpression(@"^\s*[^@\s]+@[^@\s.]+(\.[^@\s.]+)+\s*$", ErrorMessage = "Email must be a valid address.")]
    [NoNullCharacter]
    public string? Email { get; init; }

    [Required]
    [RegularExpression("^[0-9]{10}$", ErrorMessage = "Phone must be exactly 10 digits.")]
    public string? Phone { get; init; }
}

public record CustomerResponse(Guid Id, string FullName, string Email, string Phone, DateTimeOffset JoinedAt);
