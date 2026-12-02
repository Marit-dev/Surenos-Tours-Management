using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class ExpenseCategoryConfiguration : IEntityTypeConfiguration<ExpenseCategory>
{
    public void Configure(EntityTypeBuilder<ExpenseCategory> builder)
    {
        ConfigurationHelpers.Audited(builder, "ExpenseCategories");
        ConfigurationHelpers.RequiredText(builder, "ExpenseCategories", "Name", 100);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
    }
}
