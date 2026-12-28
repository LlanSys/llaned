namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record TaxRateResponse(
    Guid Id,
    string Code,
    string Name,
    decimal Percent,
    DateOnly EffectiveFrom);
