using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class ServiceLegConfiguration : IEntityTypeConfiguration<ServiceLeg>
{
    public void Configure(EntityTypeBuilder<ServiceLeg> builder)
    {
        ConfigurationHelpers.Audited(builder, "ServiceLegs");
        ConfigurationHelpers.RequiredText(builder, "ServiceLegs", "Origin", 200);
        ConfigurationHelpers.RequiredText(builder, "ServiceLegs", "Destination", 200);
        ConfigurationHelpers.Enum(builder.Property(x => x.LegType));
        ConfigurationHelpers.Enum(builder.Property(x => x.Status));
        builder.HasIndex(x => new { x.TransportServiceId, x.LegType }).IsUnique();
        builder.HasIndex(x => new { x.DriverId, x.DepartureAt, x.ArrivalAt });
        builder.HasIndex(x => new { x.VehicleId, x.DepartureAt, x.ArrivalAt });
        builder.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId);
        builder.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId);
        builder.ToTable("ServiceLegs", t =>
        {
            t.HasCheckConstraint("CK_ServiceLegs_LegType", "[LegType] IN ('Outbound', 'Return')");
            t.HasCheckConstraint("CK_ServiceLegs_Status", "[Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled')");
            t.HasCheckConstraint("CK_ServiceLegs_Schedule", "[ArrivalAt] > [DepartureAt]");
            t.HasCheckConstraint("CK_ServiceLegs_ConfirmedAssignment",
                "[Status] NOT IN ('Confirmed', 'InProgress', 'Completed') OR ([DriverId] IS NOT NULL AND [VehicleId] IS NOT NULL)");
        });
    }
}
