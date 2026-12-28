namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>What a calculation puts on a draft. Incomplete means a price, tax or exchange rate is missing, so it cannot be approved.</summary>
public sealed record InvoiceDraft(
    InvoiceClient Client,
    string? PlanName,
    int Scripts,
    Guid? ExchangeRateId,
    bool IsComplete,
    IReadOnlyList<string> HoldReasons,
    IReadOnlyList<InvoiceItem> Items);
