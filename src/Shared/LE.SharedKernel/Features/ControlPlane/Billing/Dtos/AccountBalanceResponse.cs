namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>What a client owes and has in credit. IssuedCreditNotes is true when the reader has issued credit notes for it.</summary>
public sealed record AccountBalanceResponse(
    string Currency,
    decimal Owed,
    decimal Overdue,
    decimal Credit,
    IReadOnlyList<OpenInvoiceResponse> OpenInvoices,
    IReadOnlyList<BillingStatementResponse> Statements,
    bool IssuedCreditNotes);
