using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Common;
using SurenosTours.Domain.Enums;
using SurenosTours.Infrastructure.Identity;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

internal static class ConfigurationHelpers
{
    public static void Audited<T>(EntityTypeBuilder<T> builder, string table) where T : AuditableEntity
    {
        builder.HasBaseType((Type?)null);
        builder.ToTable(table);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UpdatedByUserId);
        builder.ToTable(table, t => t.HasCheckConstraint($"CK_{table}_UpdateAudit",
            "([UpdatedAt] IS NULL AND [UpdatedByUserId] IS NULL) OR [UpdatedAt] IS NOT NULL"));
    }

    public static void Financial<T>(EntityTypeBuilder<T> builder, string table) where T : FinancialRecord
    {
        Audited(builder, table);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        Currency(builder.Property(x => x.Currency));
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.Property(x => x.IsVoided).HasDefaultValue(false);
        builder.Property(x => x.VoidReason).HasMaxLength(500);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.VoidedByUserId);
        builder.ToTable(table, t =>
        {
            t.HasCheckConstraint($"CK_{table}_Amount", "[Amount] > 0");
            t.HasCheckConstraint($"CK_{table}_Currency", "[Currency] IN ('DOP', 'USD')");
            t.HasCheckConstraint($"CK_{table}_Void",
                "([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidedByUserId] IS NULL AND [VoidReason] IS NULL) OR " +
                "([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)");
        });
    }

    public static void Currency(PropertyBuilder<Currency> property) =>
        property.HasConversion<string>().HasMaxLength(3).IsUnicode(false).UseCollation("Latin1_General_100_BIN2");

    public static void Enum<T>(PropertyBuilder<T> property, int length = 24) where T : struct, Enum =>
        property.HasConversion<string>().HasMaxLength(length).IsUnicode(false).UseCollation("Latin1_General_100_BIN2");

    public static void RequiredText<T>(EntityTypeBuilder<T> builder, string table, string property, int length) where T : class
    {
        builder.Property<string>(property).IsRequired().HasMaxLength(length);
        builder.ToTable(table, t => t.HasCheckConstraint($"CK_{table}_{property}",
            $"LEN(LTRIM(RTRIM([{property}]))) > 0"));
    }
}
