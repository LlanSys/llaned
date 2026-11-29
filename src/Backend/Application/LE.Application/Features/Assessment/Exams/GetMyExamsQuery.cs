using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

/// <summary>Exams the user can see: on offerings where they lecture or head the department, or all with manage-all.</summary>
public sealed record GetMyExamsQuery(AssessmentActor Actor, string? Status, Guid? OfferingId)
    : IRequest<AppResponse<IReadOnlyList<ExamSummaryResponse>>>, ICachableRequest
{
    public string CacheGroup => AssessmentCache.Group;
    public string Discriminator => "my-exams:" + CacheKeys.Discriminator(new { Status, OfferingId, Actor.ManageAll });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry, so a cached list could outlive a role change.
    public bool BypassCache => true;
}
