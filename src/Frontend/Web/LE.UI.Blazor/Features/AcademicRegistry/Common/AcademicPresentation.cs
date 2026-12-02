using System.Globalization;
using LE.UI.Blazor.Features.Shared.OrgSettings;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

namespace LE.UI.Blazor.Features.AcademicRegistry.Common;

/// <summary>Maps the circuit's workspace presentation preferences to registry screens.</summary>
internal sealed class AcademicPresentation(PresentationPreferences preferences) : IAcademicPresentation
{
    public CultureInfo Culture => CultureInfo.GetCultureInfo(preferences.Settings.RegionalFormat);

    public string PickerDateFormat => preferences.Settings.DateFormat.Contains("MMM", StringComparison.Ordinal)
        ? Culture.DateTimeFormat.ShortDatePattern
        : preferences.Settings.DateFormat;

    public string FormatDate(DateOnly value)
    {
        return preferences.FormatDate(value);
    }

    public string FormatInstant(DateTimeOffset value)
    {
        return preferences.Format(value);
    }

    public string TimeZoneLabel => preferences.TimeZoneLabel;

    public DateTimeOffset FromWorkspaceTime(DateTime local)
    {
        return preferences.FromWorkspaceTime(local);
    }

    public DateTime ToWorkspaceTime(DateTimeOffset value)
    {
        return preferences.ToWorkspaceTime(value);
    }
}
