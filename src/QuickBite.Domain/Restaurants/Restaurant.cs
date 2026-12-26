
namespace QuickBite.Domain.Restaurants;

public class Restaurant
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public required string City { get; set; }
    public bool IsOpen { get; set; }
    public DateTimeOffset JoinedAt { get; init; }
}
