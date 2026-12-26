using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Customers;

namespace QuickBite.Infrastructure.Data.Configurations;

internal class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> customer)
    {
        customer.Property(c => c.FullName).HasMaxLength(Customer.FullNameMaxLength);

        // Value objects are stored as plain text columns.
        customer.Property(c => c.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasMaxLength(Email.MaxLength);
        customer.HasIndex(c => c.Email).IsUnique();

        customer.Property(c => c.Phone)
            .HasConversion(phone => phone.Value, value => PhoneNumber.Create(value))
            .HasMaxLength(PhoneNumber.Length);
    }
}
