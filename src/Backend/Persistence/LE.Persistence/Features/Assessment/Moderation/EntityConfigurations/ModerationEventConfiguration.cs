using LE.Domain.Features.Assessment.Moderation.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Assessment.Moderation.EntityConfigurations;

internal sealed class ModerationEventConfiguration : IEntityTypeConfiguration<ModerationEvent>
{
    public void Configure(EntityTypeBuilder<ModerationEvent> builder)
    {
        builder.ToTable("ModerationEvents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Action).HasMaxLength(32);
        builder.Property(x => x.ActorId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.Comment).HasMaxLength(4000);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.ExamId, x.At });
    }
}
