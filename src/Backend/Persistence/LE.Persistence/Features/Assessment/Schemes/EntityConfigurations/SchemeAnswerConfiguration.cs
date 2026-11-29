using LE.Domain.Features.Assessment.Schemes.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Assessment.Schemes.EntityConfigurations;

internal sealed class SchemeAnswerConfiguration : IEntityTypeConfiguration<SchemeAnswer>
{
    public void Configure(EntityTypeBuilder<SchemeAnswer> builder)
    {
        builder.ToTable("SchemeAnswers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Kind).HasMaxLength(32);
        builder.Property(x => x.CorrectOptions).HasMaxLength(64);
        builder.Property(x => x.AcceptedAnswers).HasMaxLength(4000);
        builder.Property(x => x.NumericValue).HasPrecision(18, 6);
        builder.Property(x => x.Tolerance).HasPrecision(18, 6);
        builder.Property(x => x.Unit).HasMaxLength(32);
        builder.Property(x => x.ModelAnswer).HasMaxLength(16000);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.SchemeId, x.QuestionId, x.PartId });
    }
}
