using LE.Domain.Features.Intake.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Intake.Scripts.EntityConfigurations;

internal sealed class TranscribedAnswerConfiguration : IEntityTypeConfiguration<TranscribedAnswer>
{
    public void Configure(EntityTypeBuilder<TranscribedAnswer> builder)
    {
        builder.ToTable("TranscribedAnswers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Label).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Text).IsRequired().HasMaxLength(TranscribedAnswer.TextMaxLength);
        builder.Property(x => x.Confidence).HasPrecision(5, 4);
        builder.Property(x => x.Extractor).IsRequired().HasMaxLength(64);
        builder.Property(x => x.PageRefs).IsRequired().HasMaxLength(200);
        builder.Property(x => x.VerifiedBy).HasMaxLength(450);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.ScriptId, x.QuestionId, x.PartId });
    }
}
