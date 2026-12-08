using LE.Domain.Features.Review.Common;
using LE.Domain.Shared.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Common.Enums;

namespace LE.Application.Features.Review.Common;

/// <summary>Turns broken review rules and lost races into responses.</summary>
internal static class ReviewOutcome
{
    public static async Task<AppResponse<T>> RunAsync<T>(Func<Task<AppResponse<T>>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (ReviewRuleException exception)
        {
            return AppResponses.Failure<T>(exception.Message);
        }
        catch (ReviewSeparationException exception)
        {
            return AppResponses.Failure<T>(AppError.Forbidden(exception.Message));
        }
        catch (ReviewConflictException exception)
        {
            return AppResponses.Failure<T>(new AppError(ErrorType.Conflict, "CONFLICT", exception.Message));
        }
    }

    /// <summary>Row versions travel as text; a request carrying an old one is a conflict.</summary>
    public static string VersionOf(BaseEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return Convert.ToBase64String(entity.RowVersion);
    }

    public static void EnsureVersion(BaseEntity entity, string? expected)
    {
        if (!string.Equals(VersionOf(entity), expected, StringComparison.Ordinal))
        {
            throw new ReviewConflictException();
        }
    }
}
