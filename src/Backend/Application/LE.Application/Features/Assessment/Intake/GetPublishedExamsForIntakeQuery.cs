using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Intake;

/// <summary>
/// Named Assessment operation for Intake, without anchors: the named exams in any status when ExamIds is set;
/// otherwise published exams, optionally limited to some offerings. Callers apply their own row-level rules.
/// Always live, never cached.
/// </summary>
public sealed record GetPublishedExamsForIntakeQuery(IReadOnlyCollection<Guid>? OfferingIds, IReadOnlyCollection<Guid>? ExamIds = null)
    : IRequest<AppResponse<IReadOnlyList<PublishedExamResponse>>>, ICachableRequest
{
    public string CacheGroup => AssessmentCache.Group;
    public string Discriminator => "intake-exams:" + CacheKeys.Discriminator(new { OfferingIds, ExamIds });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
