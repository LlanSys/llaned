namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Version is the one that was read, so nobody approves figures they have not seen.</summary>
public sealed record ApproveInvoiceRequest(string Version);
