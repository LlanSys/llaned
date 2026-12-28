namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>A provider's bill for a UTC month against the ledger.</summary>
public sealed record ProviderBillCheckResponse(
    string Provider,
    string LedgerCurrency,
    decimal LedgerCost,
    decimal? BillAmount,
    string? BillCurrency,
    decimal? DifferencePercent,
    bool NeedsAttention);
