using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Features.Grading.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Grading.Scripts.EntityConfigurations;

internal sealed class ScriptGradeConfiguration : IEntityTypeConfiguration<ScriptGrade>
{
    public void Configure(EntityTypeBuilder<ScriptGrade> builder)
    {
        builder.ToTable("ScriptGrades");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Ignore(x => x.DomainEvents);

        // Computed state. Left unmapped, EF would treat it as a column.
        builder.Ignore(x => x.IsPending);
        builder.Property(x => x.RegistrationNumber).HasMaxLength(64);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.StatusDetail).HasMaxLength(ScriptGrade.DetailMaxLength);
        builder.Property(x => x.TotalMarks).HasPrecision(9, 2);
        builder.Property(x => x.MaxMarks).HasPrecision(9, 2);
        builder.Property(x => x.Provider).HasMaxLength(32);
        builder.Property(x => x.Model).HasMaxLength(128);
        builder.Property(x => x.PromptVersion).HasMaxLength(64);
        builder.Property(x => x.RequestId).HasMaxLength(128);
        builder.Property(x => x.EstimatedCostUsd).HasPrecision(18, 6);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasOne<GradingRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.RunId });
        builder.HasIndex(x => new { x.TenantId, x.ScriptId });
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });

        // One current grade per script and scheme version; older grades stay as history.
        builder.HasIndex(x => new { x.TenantId, x.ScriptId, x.SchemeVersion })
            .IsUnique()
            .HasFilter("[IsCurrent] = 1 AND [IsDeleted] = 0")
            .HasDatabaseName("UX_ScriptGrades_Current");

        builder.HasMany(x => x.Answers).WithOne().HasForeignKey(x => x.ScriptGradeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Answers).HasField("_answers").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
