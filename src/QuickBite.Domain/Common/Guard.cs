namespace QuickBite.Domain.Common;

/// <summary>
/// Last line of defence for the domain's invariants. Requests are validated before they get here,
/// so a failure means a programming error and surfaces as 500.
/// </summary>
public static class Guard
{
    public static string Text(string? value, string name, int maxLength = int.MaxValue)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed)) throw new ArgumentException($"{name} is required.", name);
        if (trimmed.Length > maxLength) throw new ArgumentException($"{name} is too long.", name);
        return trimmed;
    }

    public static string? OptionalText(string? value, string name, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : Text(value, name, maxLength);
}
