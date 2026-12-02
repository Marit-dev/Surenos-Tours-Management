using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class IncomeTransactionConfiguration : IEntityTypeConfiguration<IncomeTransaction>
{
    public void Configure(EntityTypeBuilder<IncomeTransaction> builder)
    {
        ConfigurationHelpers.Financial(builder, "IncomeTransactions");
        ConfigurationHelpers.RequiredText(builder, "IncomeTransactions", "Description", 500);
        ConfigurationHelpers.Enum(builder.Property(x => x.PaymentMethod));
        builder.HasOne<AccountReceivable>().WithMany()
            .HasForeignKey(x => new { x.AccountReceivableId, x.Currency })
            .HasPrincipalKey(x => new { x.Id, x.Currency });
        builder.HasOne<TransportService>().WithMany().HasForeignKey(x => x.TransportServiceId);
        builder.HasIndex(x => x.OccurredAt);
        builder.ToTable("IncomeTransactions", t =>
        {
            t.HasCheckConstraint("CK_IncomeTransactions_Association",
                "[AccountReceivableId] IS NULL OR [TransportServiceId] IS NULL");
            t.HasCheckConstraint("CK_IncomeTransactions_PaymentMethod",
                "[PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other')");
        });
    }
}
