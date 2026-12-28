namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record AddTaxRateRequest(
    string Code,
    string Name,
    decimal Percent,
    DateOnly EffectiveFrom,
    string Reason);
