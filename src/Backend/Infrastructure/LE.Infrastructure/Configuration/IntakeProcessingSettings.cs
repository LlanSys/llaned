using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Intake:Processing. The worker leases due scripts and runs scan, match and extract with retries.</summary>
public sealed class IntakeProcessingSettings
{
    public bool Enabled
    {
        get; init;
    }

    [Range(1, 300)]
    public int PollSeconds { get; init; } = 10;

    [Range(1, 50)]
    public int BatchSize { get; init; } = 5;

    [Range(60, 3600)]
    public int LeaseSeconds { get; init; } = 600;

    [Range(1, 10)]
    public int MaxAttempts { get; init; } = 5;
}
