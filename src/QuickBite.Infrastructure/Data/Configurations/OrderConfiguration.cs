using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;
using QuickBite.Domain.Dishes;
using QuickBite.Domain.Orders;
using QuickBite.Domain.Restaurants;

namespace QuickBite.Infrastructure.Data.Configurations;

internal class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> order)
    {
        order.Property(o => o.Id).ValueGeneratedNever();
        order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
        order.Property(o => o.Subtotal).HasPrecision(12, Money.DecimalPlaces);
        order.Property(o => o.DeliveryFee).HasPrecision(12, Money.DecimalPlaces);
        order.Property(o => o.Total).HasPrecision(12, Money.DecimalPlaces);
        order.Property(o => o.CancellationReason).HasMaxLength(Order.CancellationReasonMaxLength);
        order.Property<uint>("Version").IsRowVersion(); // PostgreSQL xmin: detects simultaneous changes
        order.HasIndex(o => new { o.CustomerId, o.PlacedAt });

        // Restrict: removing a restaurant or customer must never erase order history.
        order.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
        order.HasOne<Restaurant>().WithMany().HasForeignKey(o => o.RestaurantId).OnDelete(DeleteBehavior.Restrict);

        order.HasMany(o => o.Items).WithOne().HasForeignKey("OrderId").IsRequired();
        order.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> item)
    {
        item.Property(i => i.DishName).HasMaxLength(Dish.NameMaxLength);
        item.Property(i => i.UnitPrice).HasPrecision(10, Money.DecimalPlaces);
        item.Property(i => i.LineTotal).HasPrecision(12, Money.DecimalPlaces);
        item.HasOne<Dish>().WithMany().HasForeignKey(i => i.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
