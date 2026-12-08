using LE.Domain.Features.Reporting.Common;
using LE.Domain.Shared.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Common.Enums;

namespace LE.Application.Features.Reporting.Common;

/// <summary>Turns broken reporting rules and lost races into responses.</summary>
internal static class ReportingOutcome
{
    public static async Task<AppResponse<T>> RunAsync<T>(Func<Task<AppResponse<T>>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (ReportingRuleException exception)
        {
            return AppResponses.Failure<T>(exception.Message);
        }
        catch (ReportingConflictException exception)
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

    /// <summary>The saved record must be the one the user saw, including there being none.</summary>
    public static void EnsureVersion(BaseEntity? entity, string? expected)
    {
        var actual = entity is null ? null : VersionOf(entity);

        if (!string.Equals(actual, string.IsNullOrEmpty(expected) ? null : expected, StringComparison.Ordinal))
        {
            throw new ReportingConflictException();
        }
    }
}
