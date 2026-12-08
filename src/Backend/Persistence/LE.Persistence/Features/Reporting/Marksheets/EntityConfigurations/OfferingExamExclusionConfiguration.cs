using LE.Domain.Features.Reporting.Marksheets.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Reporting.Marksheets.EntityConfigurations;

internal sealed class OfferingExamExclusionConfiguration : IEntityTypeConfiguration<OfferingExamExclusion>
{
    public void Configure(EntityTypeBuilder<OfferingExamExclusion> builder)
    {
        builder.ToTable("OfferingExamExclusions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.CourseOfferingId, x.ExamId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_OfferingExamExclusions_Exam");
    }
}
