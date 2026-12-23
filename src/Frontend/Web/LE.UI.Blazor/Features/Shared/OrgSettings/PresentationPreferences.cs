using System.Globalization;
using LE.SharedKernel.Features.Shared.OrgSettings;
using LE.SharedKernel.Features.Shared.OrgSettings.Dtos;
namespace LE.UI.Blazor.Features.Shared.OrgSettings;

public sealed class PresentationPreferences
{
    private TimeZoneInfo _zone = TimeZoneInfo.Utc;
    private CultureInfo _culture = CultureInfo.GetCultureInfo("en-GB");
    public PresentationSettingsResponse Settings { get; private set; } = PresentationSettingsResponse.Default;
    public int PageSize => Settings.PageSize;
    public string TimeZoneLabel => Settings.TimeZone;
    public CultureInfo Culture => _culture;

    /// <summary>Numeric date pattern for date pickers; month-name formats fall back to the regional short date.</summary>
    public string PickerDateFormat => Settings.DateFormat.Contains("MMM", StringComparison.Ordinal)
        ? _culture.DateTimeFormat.ShortDatePattern
        : Settings.DateFormat;

    public event Action? Changed;

    public void Apply(PresentationSettingsResponse settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var zone = OrganizationSettingCatalog.EffectiveValue(OrganizationSettingCatalog.TimeZone, settings.TimeZone);
        var culture = OrganizationSettingCatalog.EffectiveValue(OrganizationSettingCatalog.RegionalFormat, settings.RegionalFormat);
        var date = OrganizationSettingCatalog.EffectiveValue(OrganizationSettingCatalog.DateFormat, settings.DateFormat);
        var time = OrganizationSettingCatalog.EffectiveValue(OrganizationSettingCatalog.TimeFormat, settings.TimeFormat);
        var pageSize = OrganizationSettingCatalog.IsValid(OrganizationSettingCatalog.PageSize, settings.PageSize.ToString(CultureInfo.InvariantCulture)) ? settings.PageSize : 25;
        Settings = new(zone, culture, date, time, pageSize);
        _zone = TimeZoneInfo.FindSystemTimeZoneById(zone);
        _culture = CultureInfo.GetCultureInfo(culture);
        Changed?.Invoke();
    }

    public string Format(DateTimeOffset? value)
    {
        if (value is null)
        {
            return "—";
        }
        var local = TimeZoneInfo.ConvertTime(value.Value, _zone);
        var timeFormat = Settings.TimeFormat == "12" ? "hh:mm tt" : "HH:mm";
        return local.ToString(Settings.DateFormat + " " + timeFormat + " zzz", _culture);
    }

    public string Format(DateTime? value)
    {
        // API DateTime contracts in this template represent UTC, including unspecified JSON values.
        return Format(value is null ? null : new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)));
    }

    /// <summary>The instant a wall-clock date and time in the workspace time zone stands for.</summary>
    public DateTimeOffset FromWorkspaceTime(DateTime local)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return new DateTimeOffset(unspecified, _zone.GetUtcOffset(unspecified));
    }

    /// <summary>The first instant, in UTC, of a calendar day in the workspace time zone.</summary>
    public DateTimeOffset StartOfWorkspaceDay(DateTime day)
    {
        return FromWorkspaceTime(day.Date).ToUniversalTime();
    }

    /// <summary>
    /// The last instant, in UTC, of a calendar day in the workspace time zone, for inclusive range filters. It is a
    /// microsecond before the next day because PostgreSQL rounds anything finer up to midnight.
    /// </summary>
    public DateTimeOffset EndOfWorkspaceDay(DateTime day)
    {
        return StartOfWorkspaceDay(day.Date.AddDays(1)).AddMicroseconds(-1);
    }

    /// <summary>The workspace wall-clock date and time of an instant, for date and time pickers.</summary>
    public DateTime ToWorkspaceTime(DateTimeOffset value)
    {
        return TimeZoneInfo.ConvertTime(value, _zone).DateTime;
    }

    public string FormatDate(DateOnly value)
    {
        return value.ToString(Settings.DateFormat, _culture);
    }

    public string Number(decimal value, string format = "N2")
    {
        return value.ToString(format, _culture);
    }
}
