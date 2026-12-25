using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class UsageLedgerStartConfiguration : IEntityTypeConfiguration<UsageLedgerStart>
{
    public void Configure(EntityTypeBuilder<UsageLedgerStart> builder)
    {
        builder.ToTable("UsageLedgerStart");
        builder.HasKey(start => start.Id);
        builder.Property(start => start.Id).ValueGeneratedNever();
    }
}
