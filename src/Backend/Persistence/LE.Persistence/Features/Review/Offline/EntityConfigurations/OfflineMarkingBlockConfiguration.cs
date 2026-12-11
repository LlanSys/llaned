using LE.Domain.Features.Review.Offline.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Offline.EntityConfigurations;

internal sealed class OfflineMarkingBlockConfiguration : IEntityTypeConfiguration<OfflineMarkingBlock>
{
    public void Configure(EntityTypeBuilder<OfflineMarkingBlock> builder)
    {
        builder.ToTable("OfflineMarkingBlocks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(OfflineMarkingBlock.UserIdMaxLength);
        builder.Property(x => x.BlockedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Reason).HasMaxLength(OfflineMarkingBlock.ReasonMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.TenantId, x.UserId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_OfflineMarkingBlocks_User");
    }
}
