namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record CorrectUsageCostRequest(decimal Cost, string Currency, string Reason);
