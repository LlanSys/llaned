using System.Globalization;
using System.Text;
using LE.Domain.Shared.Contracts.Settings;
using LE.SharedKernel.Features.Shared.OrgSettings;

namespace LE.Application.Features.Reporting.Common;

/// <summary>Types, dates and names for reporting files.</summary>
internal static class ReportingFiles
{
    public const string Pdf = "application/pdf";
    public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string Csv = "text/csv";
    public const string Zip = "application/zip";

    /// <summary>A date as the workspace writes it, in its own time zone.</summary>
    public static async Task<string> DateAsync(IOrgSettingsProvider settings, DateTimeOffset instant, CancellationToken cancellationToken)
    {
        var zone = await settings.GetSettingAsync(OrganizationSettingCatalog.TimeZone, cancellationToken).ConfigureAwait(false);
        var local = TimeZoneInfo.TryFindSystemTimeZoneById(zone ?? "UTC", out var found) ? TimeZoneInfo.ConvertTime(instant, found) : instant;
        return local.ToString("dd MMM yyyy", CultureInfo.GetCultureInfo("en-GB"));
    }

    public static string Name(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            var safe = char.IsAsciiLetterOrDigit(character) ? character : '-';

            if (safe != '-' || (builder.Length > 0 && builder[^1] != '-'))
            {
                builder.Append(safe);
            }
        }

        return builder.ToString().Trim('-');
    }
}
