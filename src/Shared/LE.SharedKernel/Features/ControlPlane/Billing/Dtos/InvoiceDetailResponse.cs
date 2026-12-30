namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>
/// One invoice for staff. RelatedNumber is the credit note of a credited invoice, or the invoice that a credit note takes
/// back. ApprovalProblem says why a draft cannot be approved.
/// </summary>
public sealed record InvoiceDetailResponse(
    InvoiceResponse Invoice,
    string? ClientTaxPin,
    IReadOnlyList<string> Workspaces,
    string? PlanName,
    int Scripts,
    string? TaxReference,
    string? RelatedNumber,
    IReadOnlyList<InvoiceLineResponse> Lines,
    decimal Net,
    decimal Tax,
    IReadOnlyList<string> HoldReasons,
    string? ApprovalProblem,
    bool NeedsTaxReference,
    IReadOnlyList<InvoiceDeliveryResponse> Emails,
    DateTimeOffset CalculatedAt,
    string Version);
