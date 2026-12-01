using LE.Domain.Features.Grading.Runs.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Grading.Runs.EntityConfigurations;

internal sealed class GradingRunConfiguration : IEntityTypeConfiguration<GradingRun>
{
    public void Configure(EntityTypeBuilder<GradingRun> builder)
    {
        builder.ToTable("GradingRuns");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Ignore(x => x.DomainEvents);

        // Computed state. Left unmapped, EF would treat them as columns.
        builder.Ignore(x => x.IsActive);
        builder.Ignore(x => x.IsFinished);
        builder.Property(x => x.Trigger).HasMaxLength(32);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.Provider).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Model).IsRequired().HasMaxLength(128);
        builder.Property(x => x.StatusDetail).HasMaxLength(GradingRun.DetailMaxLength);
        builder.Property(x => x.EstimatedCostUsd).HasPrecision(18, 6);
        builder.Property(x => x.StartedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CancelledBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.BatchId });
        builder.HasIndex(x => new { x.TenantId, x.ExamId });
        builder.HasIndex(x => new { x.TenantId, x.CourseOfferingId });
        builder.HasIndex(x => new { x.TenantId, x.Status });
    }
}
