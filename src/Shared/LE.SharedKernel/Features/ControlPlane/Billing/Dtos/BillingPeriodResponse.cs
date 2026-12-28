namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record BillingPeriodResponse(
    Guid Id,
    DateOnly StartsOn,
    DateOnly EndsOn,
    string State);
