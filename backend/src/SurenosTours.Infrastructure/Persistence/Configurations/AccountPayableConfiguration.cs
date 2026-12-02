using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class AccountPayableConfiguration : IEntityTypeConfiguration<AccountPayable>
{
    public void Configure(EntityTypeBuilder<AccountPayable> builder)
    {
        ConfigurationHelpers.Financial(builder, "AccountsPayable");
        builder.HasAlternateKey(x => new { x.Id, x.Currency });
        builder.Property(x => x.DueDate).HasColumnType("date");
        ConfigurationHelpers.RequiredText(builder, "AccountsPayable", "CreditorName", 200);
        ConfigurationHelpers.RequiredText(builder, "AccountsPayable", "Description", 500);
        builder.HasOne<TransportService>().WithMany().HasForeignKey(x => x.TransportServiceId);
    }
}
