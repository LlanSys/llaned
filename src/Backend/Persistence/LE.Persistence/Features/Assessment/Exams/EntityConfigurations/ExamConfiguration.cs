using LE.Domain.Features.Assessment.Exams.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Assessment.Exams.EntityConfigurations;

internal sealed class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.ToTable("Exams");
        builder.HasKey(x => x.Id);
        builder.Ignore(x => x.DomainEvents);
        builder.Ignore(x => x.OrderedSections);
        builder.Ignore(x => x.CurrentScheme);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(Exam.TitleMaxLength);
        builder.Property(x => x.Instructions).HasMaxLength(4000);
        builder.Property(x => x.Kind).HasMaxLength(32);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.TotalMarks).HasPrecision(8, 2);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.CourseOfferingId });
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasMany(x => x.Sections).WithOne().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Schemes).WithOne().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.ModerationEvents).WithOne().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Sections).HasField("_sections").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Schemes).HasField("_schemes").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.ModerationEvents).HasField("_moderationEvents").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
