using LE.Domain.Features.Intake.Batches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Intake.Batches.EntityConfigurations;

internal sealed class IntakeBatchConfiguration : IEntityTypeConfiguration<IntakeBatch>
{
    public void Configure(EntityTypeBuilder<IntakeBatch> builder)
    {
        builder.ToTable("IntakeBatches");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Ignore(x => x.DomainEvents);
        builder.Ignore(x => x.AcceptsUploads);
        builder.Property(x => x.PaperKind).HasMaxLength(32);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.Venue).HasMaxLength(IntakeBatch.VenueMaxLength);
        builder.Property(x => x.UploadedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.SubmittedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.CourseOfferingId });
        builder.HasIndex(x => new { x.TenantId, x.ExamId });
        builder.HasIndex(x => new { x.TenantId, x.Status });
    }
}
