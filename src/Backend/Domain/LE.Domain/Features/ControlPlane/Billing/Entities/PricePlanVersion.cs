using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>The amounts a plan charges. A version is published when it is saved and never changes; a new price is a new version.</summary>
public sealed class PricePlanVersion
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid PricePlanId
    {
        get; init;
    }

    public required int Number
    {
        get; init;
    }

    public decimal BaseFee
    {
        get; init;
    }

    public int IncludedScripts
    {
        get; init;
    }

    public decimal ExtraScriptPrice
    {
        get; init;
    }

    public decimal? MinimumCharge
    {
        get; init;
    }

    /// <summary>Added to the recorded cost, for cost-plus plans.</summary>
    public decimal? MarkupPercent
    {
        get; init;
    }

    /// <summary>The margin report warns below this.</summary>
    public decimal? TargetMarginPercent
    {
        get; init;
    }

    /// <summary>The tax code of every line, or null until it is decided.</summary>
    public string? TaxCode
    {
        get; init;
    }

    public DateTimeOffset PublishedAt
    {
        get; init;
    }

    public required string PublishedBy
    {
        get; init;
    }

    public InvoiceTerms TermsFor(PricingModel model)
    {
        return new InvoiceTerms(model, BaseFee, IncludedScripts, ExtraScriptPrice, MinimumCharge, MarkupPercent);
    }
}
