namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Why something was removed, retired or reversed.</summary>
public sealed record BillingReasonRequest(string Reason);
