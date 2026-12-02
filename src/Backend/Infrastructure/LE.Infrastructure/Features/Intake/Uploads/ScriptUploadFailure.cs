using LE.Domain.Features.Intake.Scripts.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Common.Enums;

namespace LE.Infrastructure.Features.Intake.Uploads;

/// <summary>Carries a failed upload's answer over to the caller's response type unchanged.</summary>
internal static class ScriptUploadFailure
{
    public static AppResponse<T> As<T>(AppResponse<Script> failed)
    {
        ArgumentNullException.ThrowIfNull(failed);
        var error = failed.Error ?? AppError.BusinessRule(failed.Message ?? "The script could not be uploaded.");
        return error.Type == ErrorType.BusinessRule ? AppResponses.Failure<T>(error.Message) : AppResponses.Failure<T>(error);
    }
}
