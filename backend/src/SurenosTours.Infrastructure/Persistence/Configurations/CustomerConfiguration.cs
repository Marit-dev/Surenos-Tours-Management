using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        ConfigurationHelpers.Audited(builder, "Customers");
        ConfigurationHelpers.RequiredText(builder, "Customers", "FirstName", 100);
        ConfigurationHelpers.RequiredText(builder, "Customers", "LastName", 100);
        ConfigurationHelpers.RequiredText(builder, "Customers", "Phone", 30);
        builder.Property(x => x.Email).HasMaxLength(254);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
    }
}
