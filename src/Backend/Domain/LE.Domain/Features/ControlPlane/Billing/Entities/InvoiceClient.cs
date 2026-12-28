namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>Who an invoice is addressed to, as printed on it.</summary>
public sealed record InvoiceClient(string Name, string? TaxPin, IReadOnlyList<string> Workspaces);
