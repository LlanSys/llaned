namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>
/// One invoice for staff. RelatedNumber names the credit notes of an invoice, or the invoice that a credit note takes
/// back. RecordedPayments is true when the reader has recorded payments for this client. ApprovalProblem says why a draft cannot be approved.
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
    decimal Paid,
    decimal Credited,
    decimal AvailableCredit,
    IReadOnlyList<InvoicePaymentResponse> Payments,
    bool RecordedPayments,
    IReadOnlyList<string> HoldReasons,
    string? ApprovalProblem,
    bool NeedsTaxReference,
    IReadOnlyList<InvoiceDeliveryResponse> Emails,
    DateTimeOffset CalculatedAt,
    string Version);
