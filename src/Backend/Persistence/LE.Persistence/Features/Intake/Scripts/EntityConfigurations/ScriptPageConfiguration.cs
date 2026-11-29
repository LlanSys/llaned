using LE.Domain.Features.Intake.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Intake.Scripts.EntityConfigurations;

internal sealed class ScriptPageConfiguration : IEntityTypeConfiguration<ScriptPage>
{
    public void Configure(EntityTypeBuilder<ScriptPage> builder)
    {
        builder.ToTable("ScriptPages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ImageKey).HasMaxLength(400);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.ScriptId, x.PageNumber });
    }
}
