using LE.Domain.Features.Intake.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Intake.Scripts.EntityConfigurations;

internal sealed class IntakeExceptionConfiguration : IEntityTypeConfiguration<IntakeException>
{
    public void Configure(EntityTypeBuilder<IntakeException> builder)
    {
        builder.ToTable("IntakeExceptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Ignore(x => x.IsOpen);
        builder.Ignore(x => x.IsMatchProblem);
        builder.Property(x => x.Kind).HasMaxLength(32);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.Detail).IsRequired().HasMaxLength(IntakeException.DetailMaxLength);
        builder.Property(x => x.Resolution).HasMaxLength(32);
        builder.Property(x => x.ResolvedBy).HasMaxLength(450);
        builder.Property(x => x.ResolutionNote).HasMaxLength(IntakeException.NoteMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.BatchId, x.Status });
        builder.HasIndex(x => x.ScriptId);
    }
}
