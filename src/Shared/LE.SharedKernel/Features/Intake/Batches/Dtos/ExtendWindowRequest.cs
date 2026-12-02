namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>A new deadline and grace period for an open student submission window.</summary>
public sealed class ExtendWindowRequest
{
    public DateTimeOffset DueAt
    {
        get; set;
    }

    public int GraceMinutes
    {
        get; set;
    }
}
