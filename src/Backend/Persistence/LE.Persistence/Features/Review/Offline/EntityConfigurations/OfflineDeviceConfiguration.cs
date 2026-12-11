using LE.Domain.Features.Review.Offline.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Offline.EntityConfigurations;

internal sealed class OfflineDeviceConfiguration : IEntityTypeConfiguration<OfflineDevice>
{
    public void Configure(EntityTypeBuilder<OfflineDevice> builder)
    {
        builder.ToTable("OfflineDevices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(OfflineDevice.UserIdMaxLength);
        builder.Property(x => x.Label).IsRequired().HasMaxLength(OfflineDevice.LabelMaxLength);
        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(OfflineDevice.HashLength);
        builder.Property(x => x.WipeKeyHash).HasMaxLength(OfflineDevice.HashLength);
        builder.Ignore(x => x.HasWipeKey);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.UserId });

        // A token hash names exactly one device.
        builder.HasIndex(x => x.TokenHash)
            .IsUnique()
            .HasDatabaseName("UX_OfflineDevices_TokenHash");

        // So does a wipe report key hash; devices registered before wipe reports have none.
        builder.HasIndex(x => x.WipeKeyHash)
            .IsUnique()
            .HasDatabaseName("UX_OfflineDevices_WipeKeyHash");
    }
}
