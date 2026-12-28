using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class PricePlanVersionConfiguration : IEntityTypeConfiguration<PricePlanVersion>
{
    public void Configure(EntityTypeBuilder<PricePlanVersion> builder)
    {
        builder.ToTable("PricePlanVersions");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.BaseFee).HasPrecision(18, 2);
        builder.Property(item => item.ExtraScriptPrice).HasPrecision(18, 4);
        builder.Property(item => item.MinimumCharge).HasPrecision(18, 2);
        builder.Property(item => item.MarkupPercent).HasPrecision(9, 4);
        builder.Property(item => item.TargetMarginPercent).HasPrecision(9, 4);
        builder.Property(item => item.TaxCode).HasMaxLength(20);
        builder.Property(item => item.PublishedBy).HasMaxLength(128).IsRequired();
        builder.HasIndex(item => new { item.PricePlanId, item.Number }).IsUnique();
        builder.HasOne<PricePlan>().WithMany().HasForeignKey(item => item.PricePlanId).OnDelete(DeleteBehavior.Restrict);
    }
}
