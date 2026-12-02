using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        ConfigurationHelpers.Audited(builder, "Vehicles");
        ConfigurationHelpers.RequiredText(builder, "Vehicles", "LicensePlate", 20);
        ConfigurationHelpers.RequiredText(builder, "Vehicles", "Description", 200);
        builder.HasIndex(x => x.LicensePlate).IsUnique();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.ToTable("Vehicles", t => t.HasCheckConstraint("CK_Vehicles_Capacity", "[Capacity] > 0"));
    }
}
