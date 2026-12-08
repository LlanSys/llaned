using LE.Domain.Features.Review.Batches.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Batches.EntityConfigurations;

internal sealed class ReviewContributorConfiguration : IEntityTypeConfiguration<ReviewContributor>
{
    public void Configure(EntityTypeBuilder<ReviewContributor> builder)
    {
        builder.ToTable("ReviewContributors");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(ReviewContributor.UserIdMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.BatchReviewId, x.UserId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_ReviewContributors_User");
    }
}
