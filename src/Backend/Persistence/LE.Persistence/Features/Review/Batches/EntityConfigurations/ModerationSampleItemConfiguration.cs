using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Batches.EntityConfigurations;

internal sealed class ModerationSampleItemConfiguration : IEntityTypeConfiguration<ModerationSampleItem>
{
    public void Configure(EntityTypeBuilder<ModerationSampleItem> builder)
    {
        builder.ToTable("ModerationSampleItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Verdict).HasMaxLength(32);
        builder.Property(x => x.Comment).HasMaxLength(ModerationSampleItem.CommentMaxLength);
        builder.Property(x => x.DecidedBy).HasMaxLength(128);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasOne<ScriptReview>().WithMany().HasForeignKey(x => x.ScriptReviewId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.BatchReviewId, x.Round, x.ScriptReviewId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_ModerationSampleItems_Script");
    }
}
