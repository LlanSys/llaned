using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

public sealed record GetExamQuery(AssessmentActor Actor, Guid ExamId) : IRequest<AppResponse<ExamDetailResponse>>, ICachableRequest
{
    public string CacheGroup => AssessmentCache.Group;
    public string Discriminator => "exam:" + ExamId.ToString("N");
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
