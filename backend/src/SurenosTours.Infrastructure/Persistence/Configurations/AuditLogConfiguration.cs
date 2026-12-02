using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurenosTours.Domain.Entities;
using SurenosTours.Infrastructure.Identity;

namespace SurenosTours.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.OccurredAt).HasDefaultValueSql("SYSUTCDATETIME()");
        ConfigurationHelpers.RequiredText(builder, "AuditLogs", "EventType", 100);
        ConfigurationHelpers.RequiredText(builder, "AuditLogs", "EntityType", 100);
        ConfigurationHelpers.RequiredText(builder, "AuditLogs", "Description", 2000);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId);
        builder.HasIndex(x => new { x.EntityType, x.EntityId, x.OccurredAt });
        builder.HasIndex(x => x.OccurredAt);
    }
}
