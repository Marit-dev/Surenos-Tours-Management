using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class ExpenseTransactionConfiguration : IEntityTypeConfiguration<ExpenseTransaction>
{
    public void Configure(EntityTypeBuilder<ExpenseTransaction> builder)
    {
        ConfigurationHelpers.Financial(builder, "ExpenseTransactions");
        ConfigurationHelpers.RequiredText(builder, "ExpenseTransactions", "Description", 500);
        ConfigurationHelpers.Enum(builder.Property(x => x.PaymentMethod));
        builder.HasOne<AccountPayable>().WithMany()
            .HasForeignKey(x => new { x.AccountPayableId, x.Currency })
            .HasPrincipalKey(x => new { x.Id, x.Currency });
        builder.HasOne<TransportService>().WithMany().HasForeignKey(x => x.TransportServiceId);
        builder.HasOne<ExpenseCategory>().WithMany().HasForeignKey(x => x.ExpenseCategoryId);
        builder.HasIndex(x => x.OccurredAt);
        builder.ToTable("ExpenseTransactions", t =>
        {
            t.HasCheckConstraint("CK_ExpenseTransactions_Association",
                "[AccountPayableId] IS NULL OR [TransportServiceId] IS NULL");
            t.HasCheckConstraint("CK_ExpenseTransactions_PaymentMethod",
                "[PaymentMethod] IN ('Cash', 'BankTransfer', 'Card', 'Other')");
        });
    }
}
