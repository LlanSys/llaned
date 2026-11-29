using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Exceptions;

/// <summary>Assigns a student, accepts or corrects an answer, or dismisses an exception.</summary>
public sealed record ResolveExceptionCommand(IntakeActor Actor, Guid ExceptionId, ResolveExceptionRequest Request) : IRequest<AppResponse<ScriptDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
