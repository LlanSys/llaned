namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>BasedOnNumber is the version shown when the change was made.</summary>
public sealed record PublishPricePlanVersionRequest(PricePlanAmounts Amounts, int BasedOnNumber, string Reason);
