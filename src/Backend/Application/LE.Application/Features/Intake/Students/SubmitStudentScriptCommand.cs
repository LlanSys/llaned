using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>
/// A student uploads their own script PDF to an open window. It replaces their earlier upload, is flagged late in
/// the grace period, and goes through the same checks as a staff upload. The upload body is never logged.
/// </summary>
public sealed record SubmitStudentScriptCommand(StudentActor Actor, Guid BatchId, string FileName, long Length, Stream Content)
    : IRequest<AppResponse<StudentReceiptResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
