using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>
/// Uploads one script PDF to an open batch. A registration number, when given, matches the script without its QR
/// codes. The upload body is never logged.
/// </summary>
public sealed record UploadScriptCommand(IntakeActor Actor, Guid BatchId, string FileName, long Length, Stream Content, string? RegistrationNumber)
    : IRequest<AppResponse<ScriptSummaryResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
