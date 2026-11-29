namespace LE.Domain.Features.Intake.Scripts.Enums;

/// <summary>Uploaded, Scanned, Matched, Extracted, Ready; Exception while a person must act; Excluded when dismissed.</summary>
public enum ScriptStatus
{
    Uploaded = 1,
    Scanned = 2,
    Matched = 3,
    Extracted = 4,
    Ready = 5,
    Exception = 6,
    Excluded = 7
}
