using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class InvoiceDeliveryConfiguration : IEntityTypeConfiguration<InvoiceDelivery>
{
    public void Configure(EntityTypeBuilder<InvoiceDelivery> builder)
    {
        builder.ToTable("InvoiceDeliveries");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Recipient).HasMaxLength(256).IsRequired();
        builder.Property(item => item.State).HasConversion<int>();
        // Two hosts that pick the same email both raise this; only the first save succeeds.
        builder.Property(item => item.Attempts).IsConcurrencyToken();
        builder.HasIndex(item => item.InvoiceId);
        builder.HasIndex(item => item.NextAttemptAt).HasFilter($"\"State\" = {(int)InvoiceDeliveryState.Pending}");
        builder.HasOne<Invoice>().WithMany().HasForeignKey(item => item.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
