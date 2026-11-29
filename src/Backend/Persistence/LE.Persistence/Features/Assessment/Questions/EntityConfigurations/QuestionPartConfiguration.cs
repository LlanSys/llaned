using LE.Domain.Features.Assessment.Questions.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Assessment.Questions.EntityConfigurations;

internal sealed class QuestionPartConfiguration : IEntityTypeConfiguration<QuestionPart>
{
    public void Configure(EntityTypeBuilder<QuestionPart> builder)
    {
        builder.ToTable("QuestionParts");
        builder.Ignore(x => x.OrderedOptions);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Label).IsRequired().HasMaxLength(8);
        builder.Property(x => x.Type).HasMaxLength(32);
        builder.Property(x => x.Stem).IsRequired().HasMaxLength(Question.StemMaxLength);
        builder.Property(x => x.MaxMarks).HasPrecision(8, 2);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => x.QuestionId);
        builder.HasIndex(x => x.ParentPartId);
        builder.HasMany(x => x.Options).WithOne().HasForeignKey(x => x.PartId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Options).HasField("_options").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
