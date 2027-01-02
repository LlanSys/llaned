using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> builder)
    {
        builder.ToTable("PaymentAllocations");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Amount).HasPrecision(18, 2);
        builder.Property(item => item.CreatedBy).HasMaxLength(100).IsRequired();
        builder.HasIndex(item => item.PaymentId);
        builder.HasIndex(item => item.InvoiceId);
        builder.HasOne<BillingPayment>().WithMany().HasForeignKey(item => item.PaymentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Invoice>().WithMany().HasForeignKey(item => item.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
