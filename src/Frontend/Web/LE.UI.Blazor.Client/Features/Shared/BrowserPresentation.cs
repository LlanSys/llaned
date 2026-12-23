using System.Globalization;
using LE.SharedKernel.Dtos.Common;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

namespace LE.UI.Blazor.Client.Features.Shared;

/// <summary>
/// Display formatting in the offline app: the en-GB regional format and the browser's own time zone. The workspace's
/// presentation settings need the server, so they are not used here; times carry their offset, as the online app shows
/// them, so a time read offline is not mistaken for the workspace's time.
/// </summary>
internal sealed class BrowserPresentation : IAcademicPresentation
{
    private const string DateFormat = "dd MMM yyyy";

    public CultureInfo Culture => CultureInfo.GetCultureInfo("en-GB");

    public string PickerDateFormat => "dd/MM/yyyy";

    public int PageSize => ListPaging.DefaultPageSize;

    public string TimeZoneLabel => TimeZoneInfo.Local.Id;

    public string FormatDate(DateOnly value)
    {
        return value.ToString(DateFormat, Culture);
    }

    public string FormatInstant(DateTimeOffset value)
    {
        return TimeZoneInfo.ConvertTime(value, TimeZoneInfo.Local).ToString(DateFormat + " HH:mm zzz", Culture);
    }

    public DateTimeOffset FromWorkspaceTime(DateTime local)
    {
        return new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZoneInfo.Local.GetUtcOffset(local));
    }

    public DateTime ToWorkspaceTime(DateTimeOffset value)
    {
        return TimeZoneInfo.ConvertTime(value, TimeZoneInfo.Local).DateTime;
    }
}
