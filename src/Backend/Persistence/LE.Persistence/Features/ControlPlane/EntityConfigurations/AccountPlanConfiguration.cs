using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class AccountPlanConfiguration : IEntityTypeConfiguration<AccountPlan>
{
    public void Configure(EntityTypeBuilder<AccountPlan> builder)
    {
        builder.ToTable("AccountPlans");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.DiscountPercent).HasPrecision(9, 4);
        builder.Property(item => item.CreatedBy).HasMaxLength(128).IsRequired();
        builder.HasIndex(item => new { item.BillingAccountId, item.StartsOn });
        builder.HasOne<BillingAccount>().WithMany().HasForeignKey(item => item.BillingAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PricePlanVersion>().WithMany().HasForeignKey(item => item.PricePlanVersionId).OnDelete(DeleteBehavior.Restrict);
    }
}
