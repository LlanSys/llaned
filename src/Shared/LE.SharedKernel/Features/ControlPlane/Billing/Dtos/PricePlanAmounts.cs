namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record PricePlanAmounts(
    decimal BaseFee,
    int IncludedScripts,
    decimal ExtraScriptPrice,
    decimal? MinimumCharge,
    decimal? MarkupPercent,
    decimal? TargetMarginPercent,
    string? TaxCode);
