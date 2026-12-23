using LE.Domain.Features.Review.SecondMarkings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Review.SecondMarkings.EntityConfigurations;

internal sealed class SecondMarkConfiguration : IEntityTypeConfiguration<SecondMark>
{
    public void Configure(EntityTypeBuilder<SecondMark> builder)
    {
        builder.ToTable("SecondMarks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Label).IsRequired().HasMaxLength(SecondMark.LabelMaxLength);
        builder.Property(x => x.Comment).HasMaxLength(SecondMark.CommentMaxLength);
        builder.Property(x => x.MaxMarks).HasPrecision(9, 2);
        builder.Property(x => x.FirstMark).HasPrecision(9, 2);
        builder.Property(x => x.Mark).HasPrecision(9, 2);
        builder.Property(x => x.ProposedMark).HasPrecision(9, 2);
        builder.Property(x => x.SettledMark).HasPrecision(9, 2);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
    }
}
