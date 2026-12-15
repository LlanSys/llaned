using LE.Domain.Features.AcademicRegistry.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.Shared.Common.Enums;

namespace LE.Application.Features.AcademicRegistry.Common;

/// <summary>Translates broken registry invariants into business-rule responses.</summary>
internal static class AcademicOutcome
{
    public static async Task<AppResponse<T>> RunAsync<T>(Func<Task<AppResponse<T>>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (AcademicRuleException exception)
        {
            return AppResponses.Failure<T>(exception.Message);
        }
    }

    public static AppResponse<T> Conflict<T>(string message)
    {
        return AppResponses.Failure<T>(new AppError(ErrorType.Conflict, "CONFLICT", message));
    }

    public static (int Page, int PageSize) Paging(int page, int pageSize)
    {
        return (Math.Max(1, page), Math.Clamp(pageSize, 1, AcademicOptions.MaxPageSize));
    }

    /// <summary>
    /// The text to search for, trimmed and kept as typed, or null when there is none. Searches ignore case through the
    /// repository's <c>WhereAnyContains</c>, which matches case-insensitively on every database provider.
    /// </summary>
    public static string? SearchTerm(string? search)
    {
        return string.IsNullOrWhiteSpace(search) ? null : search.Trim();
    }

    public static TEnum ParseEnum<TEnum>(string? value, string message) where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(value, true, out var parsed) && Enum.IsDefined(parsed) && !int.TryParse(value, out _))
        {
            return parsed;
        }

        throw new AcademicRuleException(message);
    }
}
