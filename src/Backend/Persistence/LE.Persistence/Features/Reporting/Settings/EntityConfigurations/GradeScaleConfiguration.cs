using LE.Domain.Features.Reporting.Settings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Reporting.Settings.EntityConfigurations;

internal sealed class GradeScaleConfiguration : IEntityTypeConfiguration<GradeScale>
{
    public void Configure(EntityTypeBuilder<GradeScale> builder)
    {
        builder.ToTable("GradeScales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        // Built from PassMark and BandsJson.
        builder.Ignore(x => x.Scale);
        builder.Property(x => x.Scope).HasMaxLength(32);
        builder.Property(x => x.TargetKey).IsRequired().HasMaxLength(GradeScale.TargetKeyMaxLength);
        builder.Property(x => x.BandsJson).IsRequired();
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.Scope, x.TargetKey })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_GradeScales_Target");
    }
}
