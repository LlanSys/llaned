using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

/// <summary>What a published plan version charges.</summary>
public sealed record InvoiceTerms(
    PricingModel Model,
    decimal BaseFee,
    int IncludedScripts,
    decimal ExtraScriptPrice,
    decimal? MinimumCharge,
    decimal? MarkupPercent);
