using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class InvoiceCounterConfiguration : IEntityTypeConfiguration<InvoiceCounter>
{
    public void Configure(EntityTypeBuilder<InvoiceCounter> builder)
    {
        builder.ToTable("InvoiceCounters");
        builder.HasKey(item => item.Series);
        builder.Property(item => item.Series).HasMaxLength(20);
        // Saving locks the row until the invoice is saved too; whoever read an older number fails and tries again.
        builder.Property(item => item.Last).IsConcurrencyToken();
        builder.HasData(new
        {
            Series = InvoiceCounter.Invoices,
            Last = 0
        }, new
        {
            Series = InvoiceCounter.CreditNotes,
            Last = 0
        });
    }
}
