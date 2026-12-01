using LE.Domain.Features.Grading.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Grading.Scripts.EntityConfigurations;

internal sealed class CriterionScoreConfiguration : IEntityTypeConfiguration<CriterionScore>
{
    public void Configure(EntityTypeBuilder<CriterionScore> builder)
    {
        builder.ToTable("CriterionScores");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Description).IsRequired().HasMaxLength(CriterionScore.DescriptionMaxLength);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(CriterionScore.ReasonMaxLength);
        builder.Property(x => x.Score).HasPrecision(9, 2);
        builder.Property(x => x.MaxMarks).HasPrecision(9, 2);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.AnswerGradeId, x.CriterionOrder });
    }
}
