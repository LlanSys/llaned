using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Questions.Entities;

namespace LE.Domain.Features.Assessment.Schemes.Entities;

public class RubricCriterion : AssessmentEntity
{
    [SetsRequiredMembers]
    protected RubricCriterion()
    {
    }

    public Guid SchemeId { get; private set; }
    public Guid QuestionId { get; private set; }
    public Guid? PartId { get; private set; }
    public int Order { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal MaxMarks { get; private set; }
    public string? LevelDescriptors { get; private set; }

    internal static RubricCriterion Create(Guid schemeId, GradableTarget target, CriterionDraft draft, int order)
    {
        AssessmentText.Marks(draft.MaxMarks, $"{target.Label} criterion marks");
        return new RubricCriterion
        {
            SchemeId = schemeId,
            QuestionId = target.QuestionId,
            PartId = target.PartId,
            Order = order,
            Description = AssessmentText.Required(draft.Description, $"{target.Label} criterion", 2000),
            MaxMarks = draft.MaxMarks,
            LevelDescriptors = AssessmentText.Optional(draft.LevelDescriptors, $"{target.Label} level descriptors", 4000)
        };
    }
}
