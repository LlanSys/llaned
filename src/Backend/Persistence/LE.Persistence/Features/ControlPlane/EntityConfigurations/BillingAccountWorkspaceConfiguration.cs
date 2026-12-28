using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class BillingAccountWorkspaceConfiguration : IEntityTypeConfiguration<BillingAccountWorkspace>
{
    public void Configure(EntityTypeBuilder<BillingAccountWorkspace> builder)
    {
        builder.ToTable("BillingAccountWorkspaces");
        builder.HasKey(item => item.Id);
        builder.Ignore(item => item.Range);
        builder.HasIndex(item => item.TenantId).IsUnique().HasFilter("\"EndsOn\" IS NULL");
        builder.HasIndex(item => new { item.TenantId, item.StartsOn });
        builder.HasOne<BillingAccount>().WithMany().HasForeignKey(item => item.BillingAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tenant>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Restrict);
    }
}
