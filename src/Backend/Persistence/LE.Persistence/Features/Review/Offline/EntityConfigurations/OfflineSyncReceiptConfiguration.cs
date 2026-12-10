using LE.Domain.Features.Review.Offline.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Offline.EntityConfigurations;

internal sealed class OfflineSyncReceiptConfiguration : IEntityTypeConfiguration<OfflineSyncReceipt>
{
    public void Configure(EntityTypeBuilder<OfflineSyncReceipt> builder)
    {
        builder.ToTable("OfflineSyncReceipts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.IdempotencyKey).IsRequired().HasMaxLength(OfflineSyncReceipt.KeyMaxLength);
        builder.Property(x => x.SubmittedVersion).IsRequired().HasMaxLength(OfflineSyncReceipt.VersionMaxLength);
        builder.Property(x => x.ResultVersion).HasMaxLength(OfflineSyncReceipt.VersionMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasOne<OfflineCheckout>().WithMany().HasForeignKey(x => x.CheckoutId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.CheckoutId, x.ScriptReviewId });

        // A resent change is answered from its receipt, never applied twice.
        builder.HasIndex(x => new { x.CheckoutId, x.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("UX_OfflineSyncReceipts_Key");
    }
}
