using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Exams;

public sealed record ExamWorkflowCommand(AssessmentActor Actor, Guid ExamId, ExamWorkflowAction Action, string? Comment)
    : IRequest<AppResponse<ExamDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => AssessmentCache.Invalidation;
}
