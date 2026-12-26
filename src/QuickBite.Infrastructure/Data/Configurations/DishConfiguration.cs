using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Common;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Data.Configurations;

internal class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> dish)
    {
        dish.Property(d => d.Name).HasMaxLength(Dish.NameMaxLength);
        dish.Property(d => d.Description).HasMaxLength(Dish.DescriptionMaxLength);
        dish.Property(d => d.Price).HasPrecision(10, Money.DecimalPlaces);
        dish.Property(d => d.Category).HasConversion<string>().HasMaxLength(20);
        dish.HasOne<Restaurant>().WithMany().HasForeignKey(d => d.RestaurantId).OnDelete(DeleteBehavior.Restrict);
    }
}
