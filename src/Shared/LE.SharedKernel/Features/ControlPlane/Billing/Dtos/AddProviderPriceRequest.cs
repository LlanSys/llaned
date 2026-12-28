namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Prices are in US dollars, which every provider in use charges. EffectiveFrom starts at midnight UTC.</summary>
public sealed record AddProviderPriceRequest(
    string Provider,
    string Model,
    string Unit,
    decimal InputPrice,
    decimal OutputPrice,
    int PerQuantity,
    DateOnly EffectiveFrom,
    string Source);
