namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>What a period would be charged now. Problems list what is missing before it can be invoiced.</summary>
public sealed record InvoiceCalculationResponse(
    Guid PeriodId,
    string AccountName,
    DateOnly StartsOn,
    DateOnly EndsOn,
    string Currency,
    string? PlanName,
    int Scripts,
    bool IsRunning,
    IReadOnlyList<InvoiceLineResponse> Lines,
    decimal Net,
    decimal Tax,
    decimal Total,
    IReadOnlyList<string> Problems);
