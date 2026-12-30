using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class BillingStatementConfiguration : IEntityTypeConfiguration<BillingStatement>
{
    public void Configure(EntityTypeBuilder<BillingStatement> builder)
    {
        builder.ToTable("BillingStatements");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Ignore(item => item.IsIntact);
        builder.Property(item => item.Content).IsRequired();
        builder.Property(item => item.Checksum).HasMaxLength(64).IsRequired();
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.HasIndex(item => new { item.BillingAccountId, item.CreatedAt });
        builder.HasOne<BillingAccount>().WithMany().HasForeignKey(item => item.BillingAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
