using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.AcademicRegistry.Students.EntityConfigurations;

internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RegistrationNumber).IsRequired().HasMaxLength(Student.RegistrationNumberMaxLength);
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(Student.FullNameMaxLength);
        builder.Property(x => x.Email).HasMaxLength(Student.EmailMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.RegistrationNumber }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasIndex(x => x.ProgrammeId);
        builder.HasOne<Programme>().WithMany().HasForeignKey(x => x.ProgrammeId).OnDelete(DeleteBehavior.Restrict);
    }
}
