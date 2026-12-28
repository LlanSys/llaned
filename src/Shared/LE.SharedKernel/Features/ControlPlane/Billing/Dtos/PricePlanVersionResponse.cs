namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record PricePlanVersionResponse(int Number, PricePlanAmounts Amounts, DateTimeOffset PublishedAt);
