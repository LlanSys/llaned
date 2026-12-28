using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class BillingAccountConfiguration : IEntityTypeConfiguration<BillingAccount>
{
    public void Configure(EntityTypeBuilder<BillingAccount> builder)
    {
        builder.ToTable("BillingAccounts");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.LegalName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.TaxPin).HasMaxLength(32);
        builder.PrimitiveCollection(item => item.BillingEmails).IsRequired();
        builder.Property(item => item.Currency).HasMaxLength(3).IsRequired();
        builder.Property(item => item.PeriodKind).HasConversion<int>();
        builder.Property(item => item.CreatedBy).HasMaxLength(128).IsRequired();
        builder.Property(item => item.UpdatedBy).HasMaxLength(128);
        builder.Property(item => item.RowVersion).IsRowVersion();
        builder.HasIndex(item => item.LegalName).IsUnique();
    }
}
