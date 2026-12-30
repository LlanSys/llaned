namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>TaxReference comes from eTIMS or the accounting system.</summary>
public sealed record IssueInvoiceRequest(string? TaxReference);
