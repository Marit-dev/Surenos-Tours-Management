using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        ConfigurationHelpers.Audited(builder, "Drivers");
        ConfigurationHelpers.RequiredText(builder, "Drivers", "FirstName", 100);
        ConfigurationHelpers.RequiredText(builder, "Drivers", "LastName", 100);
        ConfigurationHelpers.RequiredText(builder, "Drivers", "Phone", 30);
        ConfigurationHelpers.RequiredText(builder, "Drivers", "LicenseNumber", 50);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
    }
}
