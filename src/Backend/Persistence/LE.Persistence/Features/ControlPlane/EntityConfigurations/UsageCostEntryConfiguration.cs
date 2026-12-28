using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class UsageCostEntryConfiguration : IEntityTypeConfiguration<UsageCostEntry>
{
    public void Configure(EntityTypeBuilder<UsageCostEntry> builder)
    {
        builder.ToTable("UsageCostEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.SourceType).HasMaxLength(40).IsRequired();
        builder.Property(entry => entry.IdempotencyKey).HasMaxLength(160).IsRequired();
        builder.Property(entry => entry.Provider).HasMaxLength(64).IsRequired();
        builder.Property(entry => entry.Model).HasMaxLength(128).IsRequired();
        builder.Property(entry => entry.Unit).HasMaxLength(40).IsRequired();
        builder.Property(entry => entry.InputPrice).HasPrecision(18, 8);
        builder.Property(entry => entry.OutputPrice).HasPrecision(18, 8);
        builder.Property(entry => entry.Cost).HasPrecision(18, 8);
        builder.Property(entry => entry.Currency).HasMaxLength(3);
        builder.Property(entry => entry.RequestId).HasMaxLength(UsageCostEntry.RequestIdMaxLength);

        // Two writers cannot both complete an entry: the second finds the state already changed.
        builder.Property(entry => entry.State).HasConversion<int>().IsConcurrencyToken();
        builder.HasIndex(entry => entry.IdempotencyKey).IsUnique();
        builder.HasIndex(entry => new { entry.TenantId, entry.OccurredAt });
        builder.HasIndex(entry => new { entry.SourceType, entry.SourceId });
        builder.HasIndex(entry => entry.OccurredAt).HasFilter($"\"State\" = {(int)UsageCostState.Started}");
        builder.Property(entry => entry.Kind).HasConversion<int>().HasDefaultValue(UsageCostKind.Call).HasSentinel((UsageCostKind)0);
        builder.HasIndex(entry => entry.CorrectsEntryId);
        builder.HasOne<UsageCostEntry>().WithMany().HasForeignKey(entry => entry.CorrectsEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProviderPrice>().WithMany().HasForeignKey(entry => entry.ProviderPriceId).OnDelete(DeleteBehavior.Restrict);
    }
}
