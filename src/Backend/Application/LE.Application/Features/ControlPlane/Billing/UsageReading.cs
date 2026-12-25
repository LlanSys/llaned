namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>What a call really used, as the provider reported it.</summary>
public sealed record UsageReading(long Input, long Output, string? RequestId)
{
    /// <summary>The provider refused the call without charging.</summary>
    public static readonly UsageReading NotCharged = new(0, 0, null);
}
