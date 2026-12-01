using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Grading:Processing. The worker leases due script grades and grades them with retries and a cost guard.</summary>
public sealed class GradingProcessingSettings
{
    public bool Enabled
    {
        get; init;
    }

    [Range(1, 300)]
    public int PollSeconds { get; init; } = 10;

    [Range(1, 100)]
    public int BatchSize { get; init; } = 10;

    [Range(60, 3600)]
    public int LeaseSeconds { get; init; } = 900;

    [Range(1, 10)]
    public int MaxAttempts { get; init; } = 4;

    [Range(1, 16)]
    public int MaxParallelCalls { get; init; } = 2;
}
