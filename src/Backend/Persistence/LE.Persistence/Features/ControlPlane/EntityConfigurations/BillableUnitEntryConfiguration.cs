using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class BillableUnitEntryConfiguration : IEntityTypeConfiguration<BillableUnitEntry>
{
    public void Configure(EntityTypeBuilder<BillableUnitEntry> builder)
    {
        builder.ToTable("BillableUnitEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Unit).HasMaxLength(40).IsRequired();
        builder.HasIndex(entry => new { entry.TenantId, entry.Unit, entry.SourceId }).IsUnique();
        builder.HasIndex(entry => new { entry.TenantId, entry.OccurredAt });
    }
}
