namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>A paid call about to be made. The estimates stand in for the real quantities if they never arrive.</summary>
public sealed record UsageCall(string Provider, string Model, string Unit, long EstimatedInput, long EstimatedOutput = 0);
