using LE.Domain.Features.ControlPlane.Billing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable("ExchangeRates");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.FromCurrency).HasMaxLength(3).IsRequired();
        builder.Property(item => item.ToCurrency).HasMaxLength(3).IsRequired();
        builder.Property(item => item.Rate).HasPrecision(18, 8);
        builder.Property(item => item.Source).HasMaxLength(300).IsRequired();
        builder.Property(item => item.CreatedBy).HasMaxLength(128).IsRequired();
        builder.HasIndex(item => item.AsOf);
    }
}
