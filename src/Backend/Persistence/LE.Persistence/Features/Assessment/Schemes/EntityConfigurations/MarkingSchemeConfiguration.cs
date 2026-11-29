using LE.Domain.Features.Assessment.Schemes.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LE.Persistence.Features.Assessment.Schemes.EntityConfigurations;

internal sealed class MarkingSchemeConfiguration : IEntityTypeConfiguration<MarkingScheme>
{
    public void Configure(EntityTypeBuilder<MarkingScheme> builder)
    {
        builder.ToTable("MarkingSchemes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Reason).HasMaxLength(MarkingScheme.ReasonMaxLength);
        builder.Property(x => x.AuthoredBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Status).HasMaxLength(32);
        builder.Property(x => x.CreatedBy).IsRequired().HasMaxLength(128);
        builder.Property(x => x.UpdatedBy).HasMaxLength(128);
        builder.Property(x => x.DeletedBy).HasMaxLength(128);
        builder.HasIndex(x => new { x.ExamId, x.Version }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.HasMany(x => x.Answers).WithOne().HasForeignKey(x => x.SchemeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Criteria).WithOne().HasForeignKey(x => x.SchemeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Answers).HasField("_answers").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Criteria).HasField("_criteria").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
