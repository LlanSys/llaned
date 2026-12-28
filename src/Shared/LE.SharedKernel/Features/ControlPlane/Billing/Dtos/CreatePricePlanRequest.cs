namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record CreatePricePlanRequest(
    string Name,
    string Currency,
    string PeriodKind,
    string Model,
    PricePlanAmounts Amounts,
    string Reason);
