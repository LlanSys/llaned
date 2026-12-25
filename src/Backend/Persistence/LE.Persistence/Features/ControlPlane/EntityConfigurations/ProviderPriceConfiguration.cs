using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Persistence.Features.ControlPlane.DataContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class ProviderPriceConfiguration : IEntityTypeConfiguration<ProviderPrice>
{
    public void Configure(EntityTypeBuilder<ProviderPrice> builder)
    {
        builder.ToTable("ProviderPrices");
        builder.HasKey(price => price.Id);
        builder.Property(price => price.Provider).HasMaxLength(64).IsRequired();
        builder.Property(price => price.Model).HasMaxLength(128).IsRequired();
        builder.Property(price => price.Unit).HasMaxLength(40).IsRequired();
        builder.Property(price => price.InputPrice).HasPrecision(18, 8);
        builder.Property(price => price.OutputPrice).HasPrecision(18, 8);
        builder.Property(price => price.Currency).HasMaxLength(3).IsRequired();
        builder.Property(price => price.Source).HasMaxLength(300);
        builder.HasIndex(price => new { price.Provider, price.Model, price.Unit, price.EffectiveFrom }).IsUnique();

        builder.HasData(PublishedProviderPrices.All);
    }
}
