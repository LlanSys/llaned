using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.AcademicRegistry.Students.EntityConfigurations;

internal sealed class RosterImportConfiguration : IEntityTypeConfiguration<RosterImport>
{
    public void Configure(EntityTypeBuilder<RosterImport> builder)
    {
        builder.ToTable("RosterImports");
        builder.HasKey(x => x.Id);
        builder.Ignore(x => x.DomainEvents);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(RosterImport.FileNameMaxLength);
        builder.Property(x => x.ReportJson).IsRequired();
        builder.Property(x => x.ImportedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.OfferingId, x.CreatedAt });
        builder.HasOne<CourseOffering>().WithMany().HasForeignKey(x => x.OfferingId).OnDelete(DeleteBehavior.Restrict);
    }
}
