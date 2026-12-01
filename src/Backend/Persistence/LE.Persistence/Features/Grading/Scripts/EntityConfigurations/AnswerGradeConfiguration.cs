using LE.Domain.Features.Grading.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Grading.Scripts.EntityConfigurations;

internal sealed class AnswerGradeConfiguration : IEntityTypeConfiguration<AnswerGrade>
{
    public void Configure(EntityTypeBuilder<AnswerGrade> builder)
    {
        builder.ToTable("AnswerGrades");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Label).IsRequired().HasMaxLength(AnswerGrade.LabelMaxLength);
        builder.Property(x => x.Method).HasMaxLength(32);
        builder.Property(x => x.Reading).HasMaxLength(AnswerGrade.ReadingMaxLength);
        builder.Property(x => x.ChosenOptions).HasMaxLength(AnswerGrade.ChosenOptionsMaxLength);
        builder.Property(x => x.Score).HasPrecision(9, 2);
        builder.Property(x => x.MaxMarks).HasPrecision(9, 2);
        builder.Property(x => x.Confidence).HasPrecision(5, 4);
        builder.Property(x => x.PageRefs).HasMaxLength(AnswerGrade.PageRefsMaxLength);
        builder.Property(x => x.ReviewReason).HasMaxLength(AnswerGrade.ReviewReasonMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.ScriptGradeId, x.QuestionId, x.PartId });
        builder.HasMany(x => x.Criteria).WithOne().HasForeignKey(x => x.AnswerGradeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Criteria).HasField("_criteria").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
