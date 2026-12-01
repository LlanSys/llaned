using LE.Domain.Features.Grading.Common;
using LE.SharedKernel.Dtos.Common;

namespace LE.Application.Features.Grading.Common;

internal static class GradingOutcome
{
    public static async Task<AppResponse<T>> RunAsync<T>(Func<Task<AppResponse<T>>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (GradingRuleException exception)
        {
            return AppResponses.Failure<T>(exception.Message);
        }
    }

    public static AppResponse<T> Forbidden<T>(string message = "You do not have grading access to this offering.")
    {
        return AppResponses.Failure<T>(AppError.Forbidden(message));
    }
}
