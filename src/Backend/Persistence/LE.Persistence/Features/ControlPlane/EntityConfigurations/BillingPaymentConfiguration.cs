using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class BillingPaymentConfiguration : IEntityTypeConfiguration<BillingPayment>
{
    public void Configure(EntityTypeBuilder<BillingPayment> builder)
    {
        builder.ToTable("BillingPayments", table =>
        {
            table.HasCheckConstraint("CK_BillingPayments_Sign", "(\"ReversesPaymentId\" IS NULL AND \"Amount\" > 0) OR (\"ReversesPaymentId\" IS NOT NULL AND \"Amount\" < 0)");
        });

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Method).HasConversion<int>();
        builder.Property(item => item.Reference).HasMaxLength(100).IsRequired();
        builder.Property(item => item.ReferenceKey).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.Currency).HasMaxLength(3).IsRequired();
        // Of several people who reverse it at once, only the first save succeeds.
        builder.Property(item => item.ReversedAt).IsConcurrencyToken();
        builder.Property(item => item.Reason).HasMaxLength(500);
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();

        // The same money is not counted twice. A reversed entry frees its reference, so it can be recorded correctly.
        builder.HasIndex(item => new { item.Method, item.ReferenceKey }).IsUnique().HasFilter("\"ReversesPaymentId\" IS NULL AND \"ReversedAt\" IS NULL");
        builder.HasIndex(item => item.ReversesPaymentId).IsUnique();
        builder.HasIndex(item => new { item.BillingAccountId, item.ReceivedOn });
        builder.HasOne<BillingAccount>().WithMany().HasForeignKey(item => item.BillingAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BillingPayment>().WithMany().HasForeignKey(item => item.ReversesPaymentId).OnDelete(DeleteBehavior.Restrict);
    }
}
