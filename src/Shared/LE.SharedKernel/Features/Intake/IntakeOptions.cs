namespace LE.SharedKernel.Features.Intake;

/// <summary>Wire values for intake choices. They match the Domain enum names.</summary>
public static class IntakeOptions
{
    public const long DefaultMaxFileBytes = 52_428_800;

    public static IReadOnlyList<string> BatchStatuses { get; } = ["Open", "Submitted", "Processing", "ReadyForGrading", "NeedsAttention", "Closed"];
    public static IReadOnlyList<string> ScriptStatuses { get; } = ["Uploaded", "Scanned", "Matched", "Extracted", "Ready", "Exception", "Excluded", "Superseded"];
    public static IReadOnlyList<string> BatchSources { get; } = ["StaffUpload", "StudentSubmission"];
    public static IReadOnlyList<string> PaperKinds { get; } = ["Booklet", "PlainPaper"];
    public static IReadOnlyList<string> ExceptionStatuses { get; } = ["Open", "Resolved", "Dismissed"];
    public static IReadOnlyList<string> ResolveActions { get; } = ["AssignStudent", "Accept", "Correct", "Dismiss"];

    public static bool IsOneOf(IReadOnlyList<string> options, string? value)
    {
        ArgumentNullException.ThrowIfNull(options);
        return value is not null && options.Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    public static string Label(string? value)
    {
        return value switch
        {
            "ReadyForGrading" => "Ready for grading",
            "NeedsAttention" => "Needs attention",
            "PlainPaper" => "Plain paper",
            "Booklet" => "LlanEd booklet",
            "UnreadableQr" => "Unreadable QR",
            "QrMismatch" => "QR mismatch",
            "UnknownStudent" => "Unknown student",
            "DuplicateStudent" => "Duplicate student",
            "NotOnRoster" => "Not on roster",
            "LowConfidence" => "Low confidence",
            "ExtractionFailed" => "Extraction failed",
            "MalwareDetected" => "Failed safety scan",
            "ManualRegNo" => "Registration number",
            "Qr" => "QR code",
            "Resolved" => "Resolved by a person",
            "AssignStudent" => "Assign student",
            "Account" => "Student account",
            "Superseded" => "Replaced",
            "StudentSubmission" => "Student submissions",
            "StaffUpload" => "Staff upload",
            "Closed" => "Closed (no submissions)",
            null => string.Empty,
            _ => value
        };
    }
}
