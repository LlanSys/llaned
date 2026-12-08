using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.Domain.Shared.Contracts.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal sealed class ModuleDefinitionConfiguration : IEntityTypeConfiguration<ModuleDefinition>
{
    public void Configure(EntityTypeBuilder<ModuleDefinition> builder)
    {
        builder.ToTable("ModuleDefinitions");
        builder.HasKey(module => module.Id);
        builder.Property(module => module.Key).HasMaxLength(80).IsRequired();
        builder.HasIndex(module => module.Key).IsUnique();
        builder.Property(module => module.Name).HasMaxLength(120).IsRequired();
        builder.Property(module => module.Description).HasMaxLength(500);
        builder.Property(module => module.CreatedBy).HasMaxLength(128).IsRequired();
        builder.Property(module => module.UpdatedBy).HasMaxLength(128);
        builder.Property(module => module.RowVersion).IsRowVersion();
        builder.Ignore(module => module.IsEssential);
        builder.PrimitiveCollection(module => module.DependencyKeys).IsRequired();
        builder.HasData(
            Seed("0194f700-0000-7000-8000-000000000011", "Core", "Core workspace", "Dashboard and workspace navigation."),
            Seed("0194f700-0000-7000-8000-000000000012", "IAM", "Identity and access", "Users, roles, permissions and navigation."),
            Seed("0194f700-0000-7000-8000-000000000013", "Showcase", "Feature showcase", "Implemented example capabilities for the demo workspace."),
            Seed("0194f700-0000-7000-8000-000000000014", "Payments", "Payments", "Payment history, checkout and provider administration."),
            Seed("0194f700-0000-7000-8000-000000000015", "academic-registry", "Academic registry", "Faculties, departments, programmes, courses, terms, offerings and rosters."),
            Seed("0194f700-0000-7000-8000-000000000016", "assessment", "Assessment", "Exams, marking schemes, moderation and answer booklets."),
            Seed("0194f700-0000-7000-8000-000000000017", "intake", "Script intake", "Upload completed scripts, match them to students, read answers and work the exception queue."),
            Seed("0194f700-0000-7000-8000-000000000018", "grading", "Grading", "Mark scripts against the marking scheme: objective answers in code, written answers by a vision model, with review flags and audit."),
            Seed("0194f700-0000-7000-8000-00000000001a", "review", "Review", "Lecturers confirm or change the suggested marks, a moderator checks a sample, and marks are released to students."),
            Seed("0194f700-0000-7000-8000-00000000001b", "reporting", "Reporting", "Final marks become course results, marksheets and files for the university system."),
            Seed("0194f700-0000-7000-8000-000000000019", "submissions", "Student submissions", "Students sign in with an emailed code, download their booklet and upload their own scripts before a deadline."));
    }
    private static ModuleDefinition Seed(string id, string key, string name, string description)
    {
        return new()
        {
            Id = Guid.Parse(id),
            Key = key,
            Name = name,
            Description = description,
            DependencyKeys = key == "Core" ? [] : ["core"],
            CreatedBy = ICurrentActorProvider.SystemActor,
            CreatedAt = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };
    }
}
