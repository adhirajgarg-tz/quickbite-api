using System.Text.RegularExpressions;

namespace QuickBite.Domain.Customers;

/// <summary>Always lower case, so two spellings of one address are equal.</summary>
public partial record Email
{
    public const int MaxLength = 254;

    private Email(string value) => Value = value;

    public string Value { get; }

    public static bool IsValid(string? value) =>
        value?.Trim() is { Length: <= MaxLength } trimmed && Pattern().IsMatch(trimmed);

    public static Email Create(string value) => IsValid(value)
        ? new Email(value.Trim().ToLowerInvariant())
        : throw new ArgumentException("Email is not a valid address.", nameof(value));

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s\x00]+@[^@\s.\x00]+(\.[^@\s.\x00]+)+$")]
    private static partial Regex Pattern();
}
