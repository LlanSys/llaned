using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

/// <summary>
/// An authoring change to an editable exam. Exactly the payload for <see cref="Kind"/> is set; TargetId is the
/// section (sections, add question) or question (update or delete question) being changed.
/// </summary>
public sealed record ChangeExamCommand(
    AssessmentActor Actor,
    Guid ExamId,
    ExamChangeKind Kind,
    Guid? TargetId = null,
    ExamRequest? Details = null,
    SectionRequest? Section = null,
    QuestionRequest? Question = null,
    SchemeRequest? Scheme = null) : IRequest<AppResponse<ExamDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AssessmentCache.Invalidation;
}
