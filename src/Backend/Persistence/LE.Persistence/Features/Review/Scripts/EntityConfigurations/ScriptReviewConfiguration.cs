using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Scripts.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.Scripts.EntityConfigurations;

internal sealed class ScriptReviewConfiguration : IEntityTypeConfiguration<ScriptReview>
{
    public void Configure(EntityTypeBuilder<ScriptReview> builder)
    {
        builder.ToTable("ScriptReviews");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Ignore(x => x.DomainEvents);

        // Computed state. Left unmapped, EF would treat them as columns.
        builder.Ignore(x => x.IsApproved);
        builder.Ignore(x => x.IsClean);
        builder.Ignore(x => x.Percent);
        builder.Property(x => x.RegistrationNumber).HasMaxLength(64);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.ApprovedBy).HasMaxLength(128);
        builder.Property(x => x.TotalMarks).HasPrecision(9, 2);
        builder.Property(x => x.MaxMarks).HasPrecision(9, 2);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasOne<BatchReview>().WithMany().HasForeignKey(x => x.BatchReviewId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TenantId, x.StudentId });

        builder.HasIndex(x => new { x.BatchReviewId, x.ScriptId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_ScriptReviews_Script");

        builder.HasMany(x => x.Answers).WithOne().HasForeignKey(x => x.ScriptReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Answers).HasField("_answers").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
