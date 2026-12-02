using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Intake.Scripts.EntityConfigurations;

internal sealed class ScriptConfiguration : IEntityTypeConfiguration<Script>
{
    public void Configure(EntityTypeBuilder<Script> builder)
    {
        builder.ToTable("Scripts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Ignore(x => x.DomainEvents);

        // Computed views over the owned lists. Left unmapped, EF would treat them as extra relationships.
        builder.Ignore(x => x.OrderedPages);
        builder.Ignore(x => x.OpenExceptions);
        builder.Ignore(x => x.IsActive);
        builder.Property(x => x.RegistrationNumber).HasMaxLength(Script.RegistrationNumberMaxLength);
        builder.Property(x => x.ClaimedRegistrationNumber).HasMaxLength(Script.RegistrationNumberMaxLength);
        builder.Property(x => x.MatchMethod).HasMaxLength(32);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(Script.FileNameMaxLength);
        builder.Property(x => x.StorageKey).IsRequired().HasMaxLength(400);
        builder.Property(x => x.Sha256).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.StatusDetail).HasMaxLength(300);
        builder.Property(x => x.UploadedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ScanEngine).HasMaxLength(64);
        builder.Property(x => x.Extractor).HasMaxLength(64);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasOne<IntakeBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.BatchId, x.Sha256 });
        builder.HasIndex(x => new { x.TenantId, x.BatchId, x.StudentId });
        builder.HasIndex(x => new { x.TenantId, x.BatchId, x.SubmittedByStudentId });
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
        builder.HasMany(x => x.Pages).WithOne().HasForeignKey(x => x.ScriptId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Answers).WithOne().HasForeignKey(x => x.ScriptId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Exceptions).WithOne().HasForeignKey(x => x.ScriptId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Pages).HasField("_pages").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Answers).HasField("_answers").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Exceptions).HasField("_exceptions").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
