using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Data.Configurations;

internal class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
{
    public void Configure(EntityTypeBuilder<Restaurant> restaurant)
    {
        restaurant.Property(r => r.Name).HasMaxLength(Restaurant.NameMaxLength);
        restaurant.HasIndex(r => r.City);
    }
}
