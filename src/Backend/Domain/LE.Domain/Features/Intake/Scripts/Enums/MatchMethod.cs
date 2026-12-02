namespace LE.Domain.Features.Intake.Scripts.Enums;

/// <summary>How a script was tied to its student.</summary>
public enum MatchMethod
{
    Qr = 1,
    ManualRegNo = 2,
    Resolved = 3,

    /// <summary>A student's own upload: the signed-in account names the student.</summary>
    Account = 4
}
