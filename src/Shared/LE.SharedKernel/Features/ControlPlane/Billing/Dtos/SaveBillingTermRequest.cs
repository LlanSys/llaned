namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record SaveBillingTermRequest(DateOnly StartsOn, DateOnly EndsOn, string Reason);
