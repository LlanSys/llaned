namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record ProviderPriceResponse(
    Guid Id,
    string Provider,
    string Model,
    string Unit,
    decimal InputPrice,
    decimal OutputPrice,
    int PerQuantity,
    string Currency,
    DateTimeOffset EffectiveFrom,
    string? Source);
