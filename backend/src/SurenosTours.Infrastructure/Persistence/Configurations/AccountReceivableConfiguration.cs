using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class AccountReceivableConfiguration : IEntityTypeConfiguration<AccountReceivable>
{
    public void Configure(EntityTypeBuilder<AccountReceivable> builder)
    {
        ConfigurationHelpers.Financial(builder, "AccountsReceivable");
        builder.HasAlternateKey(x => new { x.Id, x.Currency });
        builder.Property(x => x.DueDate).HasColumnType("date");
        builder.HasIndex(x => x.TransportServiceId).IsUnique();
        builder.HasOne<TransportService>().WithOne().HasForeignKey<AccountReceivable>(x => x.TransportServiceId);
    }
}
