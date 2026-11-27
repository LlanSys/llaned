using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.AcademicRegistry.Offerings.EntityConfigurations;

internal sealed class OfferingLecturerConfiguration : IEntityTypeConfiguration<OfferingLecturer>
{
    public void Configure(EntityTypeBuilder<OfferingLecturer> builder)
    {
        builder.ToTable("OfferingLecturers");
        builder.HasKey(x => x.Id);

        // Lecturers are added through the offering aggregate with application-generated v7 identifiers.
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(AcademicReference.UserIdMaxLength);
        builder.Property(x => x.Role).HasMaxLength(32);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.OfferingId, x.UserId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.UserId });
    }
}
