using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>Intake:Windows. The worker closes student submission windows once their deadline plus grace has passed.</summary>
public sealed class IntakeWindowSettings
{
    public bool Enabled
    {
        get; init;
    } = true;

    [Range(10, 600)]
    public int PollSeconds { get; init; } = 60;
}
