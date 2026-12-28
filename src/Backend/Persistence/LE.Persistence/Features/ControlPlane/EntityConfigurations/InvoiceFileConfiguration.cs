using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class InvoiceFileConfiguration : IEntityTypeConfiguration<InvoiceFile>
{
    public void Configure(EntityTypeBuilder<InvoiceFile> builder)
    {
        builder.ToTable("InvoiceFiles");
        builder.HasKey(item => item.InvoiceId);
        builder.Ignore(item => item.IsIntact);
        builder.Property(item => item.InvoiceId).ValueGeneratedNever();
        builder.Property(item => item.Content).IsRequired();
        builder.Property(item => item.Checksum).HasMaxLength(64).IsRequired();
        builder.HasOne<Invoice>().WithOne().HasForeignKey<InvoiceFile>(item => item.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
