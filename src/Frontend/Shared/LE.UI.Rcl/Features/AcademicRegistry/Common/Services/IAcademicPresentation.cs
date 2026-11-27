using System.Globalization;

namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

/// <summary>
/// Host-provided display formatting. The web host maps it to the workspace's presentation settings
/// (regional format and date format), so registry lists and date pickers follow one tenant-chosen format.
/// </summary>
public interface IAcademicPresentation
{
    CultureInfo Culture { get; }

    /// <summary>Numeric date pattern for date pickers, for example dd/MM/yyyy.</summary>
    string PickerDateFormat { get; }

    string FormatDate(DateOnly value);

    string FormatInstant(DateTimeOffset value);
}
