using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Offline.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Offline.EntityConfigurations;

internal sealed class OfflineCheckoutConfiguration : IEntityTypeConfiguration<OfflineCheckout>
{
    public void Configure(EntityTypeBuilder<OfflineCheckout> builder)
    {
        builder.ToTable("OfflineCheckouts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        // Computed state. Left unmapped, EF would treat them as columns.
        builder.Ignore(x => x.IsCollected);
        builder.Ignore(x => x.CanSync);
        builder.Ignore(x => x.MustWipe);
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(OfflineDevice.UserIdMaxLength);
        builder.Property(x => x.DeviceLabel).IsRequired().HasMaxLength(OfflineDevice.LabelMaxLength);
        builder.Property(x => x.CodeHash).HasMaxLength(OfflineDevice.HashLength);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.Reason).HasMaxLength(OfflineCheckout.ReasonMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasOne<BatchReview>().WithMany().HasForeignKey(x => x.BatchReviewId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OfflineDevice>().WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.UserId, x.Status });

        builder.HasIndex(x => x.CodeHash)
            .IsUnique()
            .HasFilter("[CodeHash] IS NOT NULL")
            .HasDatabaseName("UX_OfflineCheckouts_CodeHash");

        // One active copy of a batch per lecturer, even when two devices ask at the same moment.
        builder.HasIndex(x => new { x.TenantId, x.UserId, x.BatchReviewId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Status] = 'Active'")
            .HasDatabaseName("UX_OfflineCheckouts_ActiveBatch");
    }
}
