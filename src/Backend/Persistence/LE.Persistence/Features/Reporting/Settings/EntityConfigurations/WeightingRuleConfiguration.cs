using LE.Domain.Features.Reporting.Settings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Reporting.Settings.EntityConfigurations;

internal sealed class WeightingRuleConfiguration : IEntityTypeConfiguration<WeightingRule>
{
    public void Configure(EntityTypeBuilder<WeightingRule> builder)
    {
        builder.ToTable("WeightingRules");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Scope).HasMaxLength(32);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.Scope, x.TargetId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_WeightingRules_Target");
    }
}
