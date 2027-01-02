using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(item => item.Id);
        builder.Ignore(item => item.ApprovalProblem);
        builder.Ignore(item => item.IsCharged);
        builder.Property(item => item.Kind).HasConversion<int>();
        builder.Property(item => item.State).HasConversion<int>();
        builder.Property(item => item.Currency).HasMaxLength(3).IsRequired();
        builder.Property(item => item.Number).HasMaxLength(40);
        builder.Property(item => item.TaxReference).HasMaxLength(100);
        builder.Property(item => item.ClientName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.ClientTaxPin).HasMaxLength(32);
        builder.Property(item => item.PlanName).HasMaxLength(100);
        builder.PrimitiveCollection(item => item.Workspaces).IsRequired();
        builder.PrimitiveCollection(item => item.HoldReasons).IsRequired();
        builder.Property(item => item.Net).HasPrecision(18, 2);
        builder.Property(item => item.Tax).HasPrecision(18, 2);
        builder.Property(item => item.Total).HasPrecision(18, 2);
        builder.Property(item => item.IssuedBy).HasMaxLength(100);
        builder.Property(item => item.RowVersion).IsRowVersion();
        builder.HasMany(item => item.Items).WithOne().HasForeignKey(item => item.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(item => item.Number).IsUnique();
        // Not unique: a balance can be credited, and credited again after a payment that covered the rest is reversed.
        builder.HasIndex(item => item.CreditsInvoiceId);
        builder.HasIndex(item => new { item.BillingAccountId, item.EndsOn });
        builder.HasIndex(item => item.CreatedAt);

        // A period has at most one invoice that still charges for it, however many hosts try.
        builder.HasIndex(item => item.BillingPeriodId).IsUnique()
            .HasFilter($"\"Kind\" = {(int)InvoiceKind.Invoice} AND \"State\" NOT IN ({(int)InvoiceState.Discarded}, {(int)InvoiceState.Credited})");

        builder.HasOne<BillingAccount>().WithMany().HasForeignKey(item => item.BillingAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BillingPeriod>().WithMany().HasForeignKey(item => item.BillingPeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExchangeRate>().WithMany().HasForeignKey(item => item.ExchangeRateId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(item => item.CreditsInvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
