namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record SendStatementRequest(DateOnly StartsOn, DateOnly EndsOn);
