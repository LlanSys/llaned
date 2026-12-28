using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class BillingChangeConfiguration : IEntityTypeConfiguration<BillingChange>
{
    public void Configure(EntityTypeBuilder<BillingChange> builder)
    {
        builder.ToTable("BillingChanges");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Summary).HasMaxLength(500).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(500).IsRequired();
        builder.Property(item => item.ChangedBy).HasMaxLength(128).IsRequired();
        builder.Property(item => item.ChangedByName).HasMaxLength(256).IsRequired();
        builder.HasIndex(item => item.ChangedAt);
        builder.HasIndex(item => new { item.BillingAccountId, item.ChangedAt });
    }
}
