using LE.Domain.Features.Reporting.Marksheets.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Reporting.Marksheets.EntityConfigurations;

internal sealed class IssuedMarksheetConfiguration : IEntityTypeConfiguration<IssuedMarksheet>
{
    public void Configure(EntityTypeBuilder<IssuedMarksheet> builder)
    {
        builder.ToTable("IssuedMarksheets");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.IssuedBy).IsRequired().HasMaxLength(IssuedMarksheet.UserIdMaxLength);
        builder.Property(x => x.Fingerprint).IsRequired().HasMaxLength(IssuedMarksheet.FingerprintMaxLength);
        builder.Property(x => x.ContentJson).IsRequired();
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        // Two people issuing at once cannot both take the same version, and a version is never reused.
        builder.HasIndex(x => new { x.TenantId, x.CourseOfferingId, x.Version })
            .IsUnique()
            .HasDatabaseName("UX_IssuedMarksheets_Version");
    }
}
