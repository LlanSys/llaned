using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

public sealed record GetSchemeHistoryQuery(AssessmentActor Actor, Guid ExamId) : IRequest<AppResponse<IReadOnlyList<SchemeResponse>>>, ICachableRequest
{
    public string CacheGroup => AssessmentCache.Group;
    public string Discriminator => "scheme-history:" + ExamId.ToString("N");
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
