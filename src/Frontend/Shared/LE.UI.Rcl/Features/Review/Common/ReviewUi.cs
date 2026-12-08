using System.Globalization;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Common.Enums;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Common;

/// <summary>Display helpers shared by review screens.</summary>
public static class ReviewUi
{
    public const int PageSize = 25;
    public const string Changed = "Someone else changed this. The latest version is shown.";

    public static IReadOnlyList<string> BatchStatuses { get; } = ["Reviewing", "InModeration", "Returned", "Final", "Released"];

    public static string Label(string? value)
    {
        return value switch
        {
            null => string.Empty,
            "InModeration" => "In Moderation",
            "AnswerSaved" => "Mark saved",
            "ScriptApproved" => "Script approved",
            "ScriptReopened" => "Script reopened",
            "UnflaggedApproved" => "Unflagged scripts approved",
            "NewGradeUsed" => "New grade used",
            "Submitted" => "Submitted for moderation",
            "SampleAdded" => "Script added to the sample",
            _ => value
        };
    }

    public static Color StatusColor(string? status)
    {
        return status switch
        {
            "Approved" or "Final" or "Released" or "Agree" => Color.Success,
            "Returned" or "Query" => Color.Warning,
            "Reviewing" or "InModeration" => Color.Info,
            _ => Color.Default
        };
    }

    public static string Marks(decimal value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static string Student(string? registrationNumber, string? name)
    {
        var number = string.IsNullOrWhiteSpace(registrationNumber) ? "Script" : registrationNumber;
        return string.IsNullOrWhiteSpace(name) ? number : $"{number} · {name}";
    }

    /// <summary>The save was based on an old version: the page shows the latest instead.</summary>
    public static bool IsConflict<T>(AppResponse<T> response)
    {
        return response.Error?.Type == ErrorType.Conflict;
    }

    public static string Message<T>(AppResponse<T> response, string fallback)
    {
        return IsConflict(response) ? Changed : response.Message ?? response.Error?.Message ?? fallback;
    }
}
