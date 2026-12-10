using LE.Domain.Features.Review.Offline.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Offline.EntityConfigurations;

internal sealed class OfflineAuditEntryConfiguration : IEntityTypeConfiguration<OfflineAuditEntry>
{
    public void Configure(EntityTypeBuilder<OfflineAuditEntry> builder)
    {
        builder.ToTable("OfflineAuditEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Kind).HasMaxLength(32);
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(OfflineAuditEntry.UserIdMaxLength);
        builder.Property(x => x.ActorId).IsRequired().HasMaxLength(OfflineAuditEntry.UserIdMaxLength);
        builder.Property(x => x.Detail).HasMaxLength(OfflineAuditEntry.DetailMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.UserId, x.Kind });
        builder.HasIndex(x => new { x.CheckoutId, x.OccurredAt });
    }
}
