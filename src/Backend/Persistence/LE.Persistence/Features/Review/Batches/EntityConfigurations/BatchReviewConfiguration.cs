using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Batches.EntityConfigurations;

internal sealed class BatchReviewConfiguration : IEntityTypeConfiguration<BatchReview>
{
    public void Configure(EntityTypeBuilder<BatchReview> builder)
    {
        builder.ToTable("BatchReviews");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Ignore(x => x.DomainEvents);

        // Computed state. Left unmapped, EF would treat them as columns or relationships.
        builder.Ignore(x => x.CanEditMarks);
        builder.Ignore(x => x.CurrentSample);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.SecondMarkingScope).HasMaxLength(32).HasDefaultValue(SecondMarkingScope.Off);
        builder.Property(x => x.SecondMarkingTolerance).HasPrecision(5, 2).HasDefaultValue(BatchReview.DefaultTolerancePercent);
        builder.Property(x => x.SecondMarkerId).HasMaxLength(ReviewContributor.UserIdMaxLength);
        builder.Property(x => x.ThirdMarkerId).HasMaxLength(ReviewContributor.UserIdMaxLength);
        builder.Property(x => x.ReturnComment).HasMaxLength(ReviewAction.CommentMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.TenantId, x.CourseOfferingId });
        builder.HasIndex(x => new { x.TenantId, x.ExamId });

        // One review per batch, even when two people open Review at the same moment.
        builder.HasIndex(x => new { x.TenantId, x.BatchId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_BatchReviews_Batch");

        builder.HasMany(x => x.Sample).WithOne().HasForeignKey(x => x.BatchReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Sample).HasField("_sample").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Contributors).WithOne().HasForeignKey(x => x.BatchReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Contributors).HasField("_contributors").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Actions).WithOne().HasForeignKey(x => x.BatchReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Actions).HasField("_actions").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
