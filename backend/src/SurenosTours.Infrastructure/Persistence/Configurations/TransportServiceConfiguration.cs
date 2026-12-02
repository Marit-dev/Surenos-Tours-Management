using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class TransportServiceConfiguration : IEntityTypeConfiguration<TransportService>
{
    public void Configure(EntityTypeBuilder<TransportService> builder)
    {
        ConfigurationHelpers.Audited(builder, "TransportServices");
        ConfigurationHelpers.RequiredText(builder, "TransportServices", "Code", 30);
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.AgreedAmount).HasPrecision(18, 2);
        ConfigurationHelpers.Currency(builder.Property(x => x.Currency));
        ConfigurationHelpers.Enum(builder.Property(x => x.TripType));
        ConfigurationHelpers.Enum(builder.Property(x => x.Status));
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
        builder.HasMany(x => x.Legs).WithOne().HasForeignKey(x => x.TransportServiceId);
        builder.Navigation(x => x.Legs).HasField("_legs").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.ToTable("TransportServices", t =>
        {
            t.HasCheckConstraint("CK_TransportServices_Passengers", "[PassengerCount] > 0");
            t.HasCheckConstraint("CK_TransportServices_Amount", "[AgreedAmount] > 0");
            t.HasCheckConstraint("CK_TransportServices_Currency", "[Currency] IN ('DOP', 'USD')");
            t.HasCheckConstraint("CK_TransportServices_TripType", "[TripType] IN ('OneWay', 'RoundTrip')");
            t.HasCheckConstraint("CK_TransportServices_Status", "[Status] IN ('Pending', 'Confirmed', 'InProgress', 'Completed', 'Cancelled')");
        });
    }
}
