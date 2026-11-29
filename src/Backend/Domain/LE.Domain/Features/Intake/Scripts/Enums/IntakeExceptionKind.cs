namespace LE.Domain.Features.Intake.Scripts.Enums;

/// <summary>Why a script needs a person.</summary>
public enum IntakeExceptionKind
{
    UnreadableQr = 1,
    QrMismatch = 2,
    UnknownStudent = 3,
    DuplicateStudent = 4,
    NotOnRoster = 5,
    LowConfidence = 6,
    ExtractionFailed = 7,
    MalwareDetected = 8
}
