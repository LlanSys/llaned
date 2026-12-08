using LE.Domain.Features.Review.Batches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Batches.EntityConfigurations;

internal sealed class ReviewActionConfiguration : IEntityTypeConfiguration<ReviewAction>
{
    public void Configure(EntityTypeBuilder<ReviewAction> builder)
    {
        builder.ToTable("ReviewActions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Kind).HasMaxLength(32);
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(ReviewAction.UserIdMaxLength);
        builder.Property(x => x.Subject).HasMaxLength(ReviewAction.SubjectMaxLength);
        builder.Property(x => x.Comment).HasMaxLength(ReviewAction.CommentMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.BatchReviewId, x.OccurredAt });
    }
}
