using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.SecondMarkings.EntityConfigurations;

internal sealed class SecondMarkingConfiguration : IEntityTypeConfiguration<SecondMarking>
{
    public void Configure(EntityTypeBuilder<SecondMarking> builder)
    {
        builder.ToTable("SecondMarkings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        // Computed state. Left unmapped, EF would treat it as a column.
        builder.Ignore(x => x.IsSettled);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.Outcome).HasMaxLength(32);
        builder.Property(x => x.ProposedBy).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.TolerancePercent).HasPrecision(5, 2);
        builder.Property(x => x.MaxMarks).HasPrecision(9, 2);
        builder.Property(x => x.FirstTotal).HasPrecision(9, 2);
        builder.Property(x => x.SecondTotal).HasPrecision(9, 2);
        builder.Property(x => x.SettledTotal).HasPrecision(9, 2);
        builder.Property(x => x.MarkerId).HasMaxLength(SecondMarking.UserIdMaxLength);
        builder.Property(x => x.SettledBy).HasMaxLength(SecondMarking.UserIdMaxLength);
        builder.Property(x => x.Reason).HasMaxLength(SecondMarking.ReasonMaxLength);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasOne<BatchReview>().WithMany().HasForeignKey(x => x.BatchReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ScriptReview>().WithMany().HasForeignKey(x => x.ScriptReviewId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ScriptReviewId, x.IsSuperseded });
        builder.HasMany(x => x.Marks).WithOne().HasForeignKey(x => x.SecondMarkingId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Marks).HasField("_marks").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
