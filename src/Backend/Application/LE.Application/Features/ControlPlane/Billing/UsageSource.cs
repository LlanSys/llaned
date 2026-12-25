namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>
/// The workspace and record that a call is made for. Attempt identifies one run of the work (its lease), so a later retry
/// is recorded as new calls.
/// </summary>
public sealed record UsageSource(Guid TenantId, string SourceType, Guid SourceId, Guid Attempt);
