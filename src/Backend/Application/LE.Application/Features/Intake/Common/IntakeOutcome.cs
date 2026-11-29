using LE.Domain.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;

namespace LE.Application.Features.Intake.Common;

internal static class IntakeOutcome
{
    public static async Task<AppResponse<T>> RunAsync<T>(Func<Task<AppResponse<T>>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (IntakeRuleException exception)
        {
            return AppResponses.Failure<T>(exception.Message);
        }
    }

    public static AppResponse<T> Forbidden<T>(string message = "You do not have intake access to this offering.")
    {
        return AppResponses.Failure<T>(AppError.Forbidden(message));
    }

    public static TEnum ParseEnum<TEnum>(string? value, string message) where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(value, true, out var parsed) && Enum.IsDefined(parsed) && !int.TryParse(value, out _))
        {
            return parsed;
        }

        throw new IntakeRuleException(message);
    }
}
