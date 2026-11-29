namespace LE.Domain.Features.Intake.Scripts.Enums;

/// <summary>An exception stays Open until resolved or dismissed.</summary>
public enum IntakeExceptionStatus
{
    Open = 1,
    Resolved = 2,
    Dismissed = 3
}
