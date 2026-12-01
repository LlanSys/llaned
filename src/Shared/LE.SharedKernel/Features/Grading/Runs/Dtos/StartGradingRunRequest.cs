namespace LE.SharedKernel.Features.Grading.Runs.Dtos;

/// <summary>Grade (or re-grade) a batch that is ready for grading.</summary>
public sealed class StartGradingRunRequest
{
    public Guid BatchId
    {
        get; set;
    }
}
