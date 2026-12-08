using System.Globalization;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Common.Enums;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Common;

/// <summary>Display helpers shared by reporting screens.</summary>
public static class ReportingUi
{
    public const int PageSize = 25;

    public static string Label(string? value)
    {
        return value switch
        {
            null => string.Empty,
            "Cat" => "CAT",
            "MainExam" => "Main Exam",
            _ => value
        };
    }

    public static Color StatusColor(string? status)
    {
        return status switch
        {
            "Pass" => Color.Success,
            "Fail" => Color.Error,
            _ => Color.Warning
        };
    }

    public static string Mark(decimal? value)
    {
        return value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "-";
    }

    public static bool IsConflict<T>(AppResponse<T> response)
    {
        return response.Error?.Type == ErrorType.Conflict;
    }

    public static string Message<T>(AppResponse<T> response, string fallback)
    {
        return response.Message ?? response.Error?.Message ?? fallback;
    }
}
