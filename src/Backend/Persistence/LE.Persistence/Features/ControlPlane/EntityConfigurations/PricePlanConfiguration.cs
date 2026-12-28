using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class PricePlanConfiguration : IEntityTypeConfiguration<PricePlan>
{
    public void Configure(EntityTypeBuilder<PricePlan> builder)
    {
        builder.ToTable("PricePlans");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Name).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Currency).HasMaxLength(3).IsRequired();
        builder.Property(item => item.PeriodKind).HasConversion<int>();
        builder.Property(item => item.Model).HasConversion<int>();
        builder.HasIndex(item => item.Name).IsUnique();
    }
}
