using LE.Domain.Features.Review.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Scripts.EntityConfigurations;

internal sealed class AnswerReviewConfiguration : IEntityTypeConfiguration<AnswerReview>
{
    public void Configure(EntityTypeBuilder<AnswerReview> builder)
    {
        builder.ToTable("AnswerReviews");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Label).IsRequired().HasMaxLength(AnswerReview.LabelMaxLength);
        builder.Property(x => x.MaxMarks).HasPrecision(9, 2);
        builder.Property(x => x.SuggestedMark).HasPrecision(9, 2);
        builder.Property(x => x.FinalMark).HasPrecision(9, 2);
        builder.Property(x => x.Decision).HasMaxLength(32);
        builder.Property(x => x.InternalReason).HasMaxLength(AnswerReview.ReasonMaxLength);
        builder.Property(x => x.StudentComment).HasMaxLength(AnswerReview.StudentCommentMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.ScriptReviewId, x.AnswerOrder });
    }
}
