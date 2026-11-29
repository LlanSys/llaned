using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

public sealed record ReviseSchemeCommand(AssessmentActor Actor, Guid ExamId, ReviseSchemeRequest Request)
    : IRequest<AppResponse<ExamDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AssessmentCache.Invalidation;
}
