using QuickBite.Domain.Common;

namespace QuickBite.Domain.Restaurants;

public class Restaurant : Entity
{
    public const int NameMaxLength = 100;

    private Restaurant() { }

    public string Name { get; private set; } = null!;
    public string City { get; private set; } = null!;
    public bool IsOpen { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>A new restaurant starts closed.</summary>
    public static Restaurant Onboard(string name, string city, DateTimeOffset now, Guid? id = null) => new()
    {
        Id = id ?? NewId(),
        Name = Guard.Text(name, nameof(name), NameMaxLength),
        City = Guard.Text(city, nameof(city)),
        JoinedAt = now
    };

    public void Open() => IsOpen = true;

    public void Close() => IsOpen = false;
}
