using LE.Domain.Features.Assessment.Questions.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Assessment.Questions.EntityConfigurations;

internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("Questions");
        builder.Ignore(x => x.OrderedOptions);
        builder.Ignore(x => x.TopLevelParts);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Number).IsRequired().HasMaxLength(16);
        builder.Property(x => x.Type).HasMaxLength(32);
        builder.Property(x => x.Stem).IsRequired().HasMaxLength(Question.StemMaxLength);
        builder.Property(x => x.MaxMarks).HasPrecision(8, 2);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => x.SectionId);
        builder.HasMany(x => x.Parts).WithOne().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Options).WithOne().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Parts).HasField("_parts").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Options).HasField("_options").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
