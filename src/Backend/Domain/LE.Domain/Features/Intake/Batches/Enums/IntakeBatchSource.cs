namespace LE.Domain.Features.Intake.Batches.Enums;

/// <summary>Who uploads: staff (the Phase 3 batch) or students themselves through a submission window.</summary>
public enum IntakeBatchSource
{
    StaffUpload = 1,
    StudentSubmission = 2
}
