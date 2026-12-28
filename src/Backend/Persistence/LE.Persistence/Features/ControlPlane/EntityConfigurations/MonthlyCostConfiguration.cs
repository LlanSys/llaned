using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class MonthlyCostConfiguration : IEntityTypeConfiguration<MonthlyCost>
{
    public void Configure(EntityTypeBuilder<MonthlyCost> builder)
    {
        builder.ToTable("MonthlyCosts");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Kind).HasConversion<int>();
        builder.Property(item => item.Name).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 4);
        builder.Property(item => item.Currency).HasMaxLength(3).IsRequired();
        builder.Property(item => item.CreatedBy).HasMaxLength(128).IsRequired();
        builder.HasIndex(item => new { item.Month, item.Kind });
    }
}
