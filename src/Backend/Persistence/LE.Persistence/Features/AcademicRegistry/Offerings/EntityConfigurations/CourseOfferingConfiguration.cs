using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using LE.Domain.Features.AcademicRegistry.Terms.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.AcademicRegistry.Offerings.EntityConfigurations;

internal sealed class CourseOfferingConfiguration : IEntityTypeConfiguration<CourseOffering>
{
    public void Configure(EntityTypeBuilder<CourseOffering> builder)
    {
        builder.ToTable("CourseOfferings");
        builder.HasKey(x => x.Id);
        builder.Ignore(x => x.DomainEvents);
        builder.Property(x => x.GroupCode).IsRequired().HasMaxLength(CourseOffering.GroupMaxLength);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.CourseId, x.TermId, x.GroupCode }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.TermId);
        builder.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AcademicTerm>().WithMany().HasForeignKey(x => x.TermId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Lecturers).WithOne().HasForeignKey(x => x.OfferingId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lecturers).HasField("_lecturers").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
