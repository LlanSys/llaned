using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Batches;

/// <summary>
/// "Close and grade now": closes an open student window before its deadline. Grading starts once every submitted
/// script is ready; a window with no submissions is closed without grading.
/// </summary>
public sealed record CloseWindowCommand(IntakeActor Actor, Guid BatchId) : IRequest<AppResponse<BatchDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
