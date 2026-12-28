using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class BillingPeriodConfiguration : IEntityTypeConfiguration<BillingPeriod>
{
    public void Configure(EntityTypeBuilder<BillingPeriod> builder)
    {
        builder.ToTable("BillingPeriods");
        builder.HasKey(item => item.Id);
        builder.Ignore(item => item.Range);
        builder.Property(item => item.State).HasConversion<int>().IsConcurrencyToken();
        builder.HasIndex(item => new { item.BillingAccountId, item.StartsOn }).IsUnique();
        builder.HasIndex(item => new { item.StartsOn, item.EndsOn });
        builder.HasOne<BillingAccount>().WithMany().HasForeignKey(item => item.BillingAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
