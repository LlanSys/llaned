using System.Globalization;

namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

/// <summary>
/// Host-provided display formatting. The web host maps it to the workspace's presentation settings
/// (regional format and date format), so registry lists and date pickers follow one tenant-chosen format.
/// </summary>
public interface IAcademicPresentation
{
    CultureInfo Culture
    {
        get;
    }

    /// <summary>Numeric date pattern for date pickers, for example dd/MM/yyyy.</summary>
    string PickerDateFormat
    {
        get;
    }

    /// <summary>Rows per page in lists, from the workspace's page-size setting.</summary>
    int PageSize
    {
        get;
    }

    string FormatDate(DateOnly value);

    string FormatInstant(DateTimeOffset value);

    /// <summary>The workspace time zone name, shown beside time inputs.</summary>
    string TimeZoneLabel
    {
        get;
    }

    /// <summary>The instant a wall-clock date and time entered in the workspace time zone stands for.</summary>
    DateTimeOffset FromWorkspaceTime(DateTime local);

    /// <summary>The workspace wall-clock date and time of an instant, for date and time pickers.</summary>
    DateTime ToWorkspaceTime(DateTimeOffset value);
}
