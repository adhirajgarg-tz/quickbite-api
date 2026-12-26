namespace QuickBite.Domain.Customers;

public record PhoneNumber
{
    public const int Length = 10;

    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public static bool IsValid(string? value) => value is { Length: Length } && value.All(char.IsAsciiDigit);

    public static PhoneNumber Create(string value) => IsValid(value)
        ? new PhoneNumber(value)
        : throw new ArgumentException("A phone number has exactly 10 digits.", nameof(value));

    public override string ToString() => Value;
}
